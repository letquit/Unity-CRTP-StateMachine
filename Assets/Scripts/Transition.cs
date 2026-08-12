using System;

/// <summary>
/// 转换基类：类型擦除层，提供异构转换的统一调用接口。
/// 
/// 💡 存在的根本原因：
///   CharacterState.transitions 是 List&lt;Transition&gt;，
///   需存储 Transition&lt;MoveState&gt;、Transition&lt;IdleState&gt; 等
///   泛型参数异构的实例。C# 不支持 List&lt;Transition&lt;?&gt;&gt;，
///   故以非泛型基类作为公共引用类型。
///   
/// 💡 Evaluate/Apply 的职责分离：
///   Evaluate 是纯谓词，无副作用，可安全重复调用；
///   Apply 是状态变更操作，仅在 Evaluate 返回 true 后执行。
///   两者分离使 GetTransition() 能线性扫描而不触发意外切换，
///   仅当调用方显式 Apply 时才产生状态变更。
/// </summary>
public abstract class Transition
{
    /// <summary>
    /// 转换条件评估：返回 true 表示应触发此转换。
    /// 由具体状态在 Tick 前调用，首个返回 true 者生效。
    /// 实现应为轻量级检查，避免在热路径上引入开销。
    /// </summary>
    public abstract bool Evaluate();
    
    /// <summary>
    /// 执行状态切换：接收状态机引用，触发目标状态进入。
    /// 参数类型为 CharacterStateMachine（非泛型），
    /// 因为调用方（CharacterState.GetTransition 的消费者）
    /// 仅持有非泛型引用。泛型信息在派生类内部恢复。
    /// </summary>
    public abstract void Apply(CharacterStateMachine machine);
}

/// <summary>
/// 类型安全转换：CRTP 泛型派生，将目标状态编码为类型参数。
/// 
/// 💡 where TState : CharacterState&lt;TState&gt; 的双重保证：
///   1. TState 必须是合法的 CRTP 状态（自引用约束）；
///   2. target 字段的静态类型为 TState，
///      使 machine.ChangeState(target) 精确匹配
///      ChangeState&lt;TState&gt;(TState) 的泛型签名，
///      编译器直接验证类型一致性，无需运行时 cast。
///      
/// 💡 readonly 字段的不可变契约：
///   target 和 condition 在构造后不可更改，
///   转换的目标与条件在创建时即完全确定。
///   这使 Transition&lt;T&gt; 成为值语义对象：
///   相同构造参数的两个实例行为完全等价，
///   可安全缓存、复用、跨状态共享。
///   状态图的边在运行时是不可变的类型化常量。
///   
/// 💡 Func&lt;bool&gt; 而非 Predicate/自定义委托：
///   Func&lt;bool&gt; 是 .NET 标准委托，与 lambda 语法无缝集成，
///   使转换条件的声明内联于状态初始化代码：
///     SetTransition(new Transition&lt;IdleState&gt;(idle, () =&gt; !isMoving));
///   条件逻辑与状态定义在同一作用域内可见，
///   提升状态图的可读性与局部性。
/// </summary>
public class Transition<TState> : Transition where TState : CharacterState<TState>
{
    /// <summary>
    /// 转换条件：运行时动态谓词。
    /// 每帧 Evaluate 时被调用，返回值决定转换是否激活。
    /// 闭包可捕获状态相关变量（如速度、输入标志），
    /// 使条件表达式自然嵌入状态上下文。
    /// </summary>
    private readonly Func<bool> condition;
    
    /// <summary>
    /// 目标状态实例：编译期类型绑定的跳转终点。
    /// 
    /// 💡 静态类型 TState 的关键作用：
    ///   Apply 中 machine.ChangeState(target) 调用时，
    ///   编译器根据 target 的静态类型 TState
    ///   推断 ChangeState 的泛型参数，
    ///   生成 ChangeState&lt;TState&gt;(target) 的直接调用。
    ///   若 target 声明为 CharacterState（非泛型），
    ///   则需运行时类型检查或反射才能调用正确的泛型重载，
    ///   破坏 CRTP 的零开销保证。
    ///   TState 类型参数使"跳转目标"从运行时数据
    ///   提升为编译期类型信息。
    /// </summary>
    private readonly TState target;

    /// <summary>
    /// 构造即绑定：目标与条件在创建时确定，此后不可变。
    /// 
    /// 💡 参数顺序 target, condition 的设计意图：
    ///   目标状态是转换的"身份"，条件是"触发规则"，
    ///   身份优先于规则符合认知习惯。
    ///   在 IDE 自动补全中，先填写目标状态
    ///   可获得该状态类型的智能提示，
    ///   再编写条件 lambda 时上下文已明确。
    /// </summary>
    public Transition(TState target, Func<bool> condition)
    {
        this.target = target;
        this.condition = condition;
    }
    
    /// <summary>
    /// 条件评估：委托调用，无额外分配。
    /// Func&lt;bool&gt;.Invoke() 在 JIT/AOT 下通常内联，
    /// 开销等同于直接方法调用。
    /// </summary>
    public override bool Evaluate() => condition();
    
    /// <summary>
    /// 类型安全状态切换：泛型分发的终点。
    /// 
    /// 💡 machine.ChangeState(target) 的编译期解析过程：
    ///   1. target 静态类型 = TState；
    ///   2. ChangeState 有泛型重载 ChangeState&lt;U&gt;(U)
    ///      where U : CharacterState&lt;U&gt;；
    ///   3. 编译器推断 U = TState，验证 TState 满足约束；
    ///   4. 生成直接调用 ChangeState&lt;TState&gt;(target)。
    ///   
    ///   整个过程无装箱、无 cast、无反射、无 vtable 查找。
    ///   这是 CRTP 状态机"类型安全 + 零开销"承诺的最终兑现点：
    ///   从 Transition&lt;T&gt; 的构造到 ChangeState&lt;T&gt; 的执行，
    ///   T 作为类型常量贯穿始终，从未退化为运行时值。
    /// </summary>
    public override void Apply(CharacterStateMachine machine)
    {
        machine.ChangeState(target);    // Type-safe generic dispatch
    }
}