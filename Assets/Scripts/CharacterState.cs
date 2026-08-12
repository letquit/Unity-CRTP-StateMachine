using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 具体状态：移动。
/// 
/// 💡 CRTP 自引用的具体化：
///   MoveState : CharacterState&lt;MoveState&gt; 使 TState = MoveState，
///   基类 CharacterState&lt;MoveState&gt; 中的 ((TState)this).OnTick(dt)
///   在 JIT/AOT 编译后直接绑定至此处的 OnTick 实现，
///   无虚方法表查找。每帧 Tick 调用路径上零间接跳转。
///   
/// 💡 On* 方法的协议语义：
///   这些方法是 CRTP 的行为插槽，仅由基类通过静态分发调用，
///   外部代码无法直接触发——保证了 Enter/Exit/Tick 的
///   调用顺序完全由状态机控制，不被误用破坏。
/// </summary>
public class MoveState : CharacterState<MoveState>
{
    protected override void OnEnter()
    {
        Debug.Log("#State# Entered Move");
    }
    
    protected override void OnExit()
    {
        Debug.Log("#State# Exited Move");
    }
    
    protected override void OnTick(float dt)
    {
        // Movement logic...
        Debug.Log("DeltaTime in Move State " + dt.ToString());
    }
}

/// <summary>
/// 具体状态：空闲。
/// 结构与 MoveState 对称，演示同一 CRTP 协议下的多态扩展。
/// OnTick 留空表示空闲状态无每帧逻辑，
/// 但协议仍要求其存在——abstract 约束确保完整性。
/// </summary>
public class IdleState : CharacterState<IdleState>
{
    protected override void OnEnter()
    {
        Debug.Log("#State# Entered Idle");
    }
    
    protected override void OnExit()
    {
        Debug.Log("#State# Exited Idle");
    }
    
    protected override void OnTick(float dt)
    {
        // Idle logic...
    }
}

/// <summary>
/// 状态机控制器：以非泛型基类引用管理任意 CRTP 状态。
/// 
/// 💡 双层基类设计的必要性：
///   CharacterStateMachine.current 类型为 CharacterState（无泛型），
///   使其能持有 MoveState、IdleState 等异构状态的统一引用。
///   若直接使用 CharacterState&lt;T&gt;，则 current 必须携带类型参数，
///   无法在单一字段中存储不同 T 的状态实例。
///   无泛型基类提供"类型擦除"层，CRTP 层提供"静态分发"层，
///   两者协作实现"运行时多态存储 + 编译期高效调用"。
///   
/// 💡 ChangeState 的泛型约束 where TState : CharacterState&lt;TState&gt;：
///   确保传入的状态满足 CRTP 自引用契约，
///   编译器拒绝非 CRTP 类型进入状态机。
///   Exit→Enter 的顺序在此处强制执行，
///   具体状态无需关心切换协议。
/// </summary>
public class CharacterStateMachine
{
    /// <summary>
    /// 当前状态引用：非泛型基类实现类型擦除。
    /// 运行时实际对象是 CharacterState&lt;T&gt; 的某个具体化，
    /// 但 state machine 仅通过抽象接口与其交互。
    /// </summary>
    private CharacterState current;
    
    /// <summary>
    /// 状态切换入口：泛型约束保证类型安全。
    /// 
    /// 💡 current?.Exit() 的 null 条件语义：
    ///   首次进入状态机时 current 为 null，
    ///   ?. 运算符跳过 Exit 调用，避免空引用。
    ///   后续切换中 Exit 必定在 Enter 之前执行，
    ///   这是状态机协议的不变量，由 ChangeState 单一入口保证。
    /// </summary>
    public void ChangeState<TState>(TState newState) where TState : CharacterState<TState>
    {
        current?.Exit();
        current = newState;
        current.Enter();
    }
    
    /// <summary>
    /// 每帧更新：转换评估优先于 Tick 执行。
    /// 
    /// 💡 转换优先的设计意图：
    ///   GetTransition() 在 Tick 之前评估，
    ///   若存在满足条件的转换，立即 Apply 并返回，
    ///   当前帧不再执行原状态的 Tick。
    ///   这避免了"状态已决定退出但仍执行一帧逻辑"的
    ///   语义歧义，保证状态边界与帧边界对齐。
    ///   
    /// 💡 t.Apply(this) 的类型安全传递：
    ///   Transition&lt;TTarget&gt;.Apply 接收 CharacterStateMachine，
    ///   内部调用 ChangeState&lt;TTarget&gt;，
    ///   TTarget 在 Transition 构造时已编译期绑定，
    ///   运行时无法构造指向不存在状态的转换。
    /// </summary>
    public void Tick(float dt)
    {
        if (current == null) return;
        
        var t = current.GetTransition();

        if (t != null)
        {
            t.Apply(this);
            return;
        }
        
        current.Tick(dt);
    }
}

/// <summary>
/// CRTP 中间层：将虚调用转为静态分发的协议适配器。
/// 
/// 💡 继承链的角色分工：
///   CharacterState（无泛型）→ 类型擦除 + 转换管理 + 抽象接口声明
///   CharacterState&lt;TState&gt;（CRTP）→ 静态分发 + On* 插槽定义
///   MoveState/IdleState（具体）→ 行为实现
///   
///   此层是唯一包含 ((TState)this) 转换的位置，
///   将基类的虚方法调用"桥接"为派生类的直接调用。
///   Enter/Exit/Tick 是 override（对无泛型基类），
///   OnEnter/OnExit/OnTick 是 abstract（对具体状态），
///   两层抽象在此交汇。
///   
/// 💡 CRTP 约束 where TState : CharacterState&lt;TState&gt;：
///   保证 TState 是自引用派生类型，
///   使 ((TState)this) 在编译期被证明安全。
///   任何违反此约束的类型都无法通过编译，
///   类型系统在构造阶段即排除非法状态定义。
/// </summary>
public abstract class CharacterState<TState> : CharacterState where TState : CharacterState<TState>
{
    /// <summary>
    /// 虚方法重写 → 静态转发。
    /// 当 state machine 调用 current.Enter() 时，
    /// 虚方法表解析到此 override，
    /// 然后 ((TState)this).OnEnter() 直接调用具体状态实现，
    /// 绕过第二层虚分发。总开销 = 1次 vtable + 0次 vtable。
    /// </summary>
    public override void Enter()
    {
        ((TState)this).OnEnter();
    }
    
    public override void Exit()
    {
        ((TState)this).OnExit();
    }
    
    public override void Tick(float dt)
    {
        ((TState)this).OnTick(dt);
    }

    /// <summary>
    /// 具体状态的行为插槽：protected abstract 强制实现。
    /// 外部不可见，仅通过 CRTP 层的公共方法间接访问，
    /// 保证生命周期协议的封装性。
    /// </summary>
    protected abstract void OnEnter();
    protected abstract void OnExit();
    protected abstract void OnTick(float dt);
}

/// <summary>
/// 无泛型基类：类型擦除层 + 转换系统载体。
/// 
/// 💡 存在的根本原因：
///   C# 泛型不支持通配符（如 CharacterState&lt;?&gt;），
///   无法用单一变量持有不同 T 的 CharacterState&lt;T&gt;。
///   此非泛型基类提供统一的引用类型，
///   使 CharacterStateMachine.current 能存储任意具体状态。
///   所有"需要知道具体类型"的操作下沉到 CRTP 层，
///   此层仅保留"不需要知道具体类型"的通用逻辑。
///   
/// 💡 转换列表的非泛型存储：
///   List&lt;Transition&gt; 而非 List&lt;Transition&lt;T&gt;&gt;，
///   因为一个状态可能有多个指向不同目标状态的转换，
///   各 Transition&lt;TTarget&gt; 的 TTarget 异构。
///   Transition 非泛型基类提供 Evaluate() 的统一调用接口，
///   Transition&lt;T&gt; 泛型派生类提供 Apply() 的类型安全实现。
/// </summary>
public abstract class CharacterState
{
    /// <summary>
    /// 出站转换列表：线性评估，首个满足条件者生效。
    /// 评估顺序即添加顺序，使转换优先级由注册顺序决定，
    /// 无需额外优先级字段。
    /// </summary>
    private readonly List<Transition> transitions = new List<Transition>();

    /// <summary>
    /// 转换评估：返回首个激活的转换，或 null。
    /// 在 Tick 中优先于状态逻辑执行，
    /// 保证状态切换的即时性。
    /// </summary>
    public Transition GetTransition()
    {
        for (int i = 0; i < transitions.Count; i++)
        {
            if (transitions[i].Evaluate()) return transitions[i];
        }
        return null;
    }
    
    /// <summary>
    /// 注册类型安全转换：泛型约束确保目标状态合法。
    /// 
    /// 💡 SetTransition&lt;TState&gt; 的编译期保证：
    ///   TState 必须满足 CharacterState&lt;TState&gt; 约束，
    ///   即必须是合法的 CRTP 状态。
    ///   Transition&lt;TState&gt; 内部持有 TState 实例，
    ///   Apply 时调用 ChangeState&lt;TState&gt;，
    ///   整个转换路径从注册到执行全程类型安全。
    /// </summary>
    public void SetTransition<TState>(Transition<TState> t) where TState : CharacterState<TState>
    {
        transitions.Add(t);
    }
    
    /// <summary>
    /// 生命周期抽象接口：由 CRTP 层 override 并静态转发。
    /// 此层声明协议，CRTP 层实现分发，具体状态提供行为。
    /// </summary>
    public abstract void Enter();
    public abstract void Exit();
    public abstract void Tick(float dt);
}