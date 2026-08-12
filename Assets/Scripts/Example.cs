using System;
using UnityEngine;

/// <summary>
/// Unity 集成层：将 CRTP 状态机锚定至 MonoBehaviour 生命周期。
/// 
/// 💡 MonoBehaviour 作为"外部世界适配器"：
///   CRTP 状态机本身是纯 C# 对象，不依赖 UnityEngine；
///   Example 负责将 Unity 特有的时间源（Time.deltaTime）、
///   输入系统（Input.anyKey）和生命周期回调（Start/Update）
///   注入状态机，保持核心架构的可测试性与引擎无关性。
///   
/// 💡 machine 字段的非泛型声明：
///   CharacterStateMachine 内部以 CharacterState（无泛型基类）
///   持有当前状态，使单一字段能管理任意 CRTP 状态。
///   Example 无需知道具体状态类型，仅驱动 Tick 即可。
/// </summary>
public class Example : MonoBehaviour
{
    /// <summary>
    /// 状态机实例：在 Start 中初始化，Update 中每帧驱动。
    /// 生命周期与 MonoBehaviour 绑定，随 GameObject 激活/禁用。
    /// </summary>
    private CharacterStateMachine machine;
    
    /// <summary>
    /// 共享状态变量：被 Transition lambda 闭包捕获。
    /// 
    /// 💡 闭包绑定的语义：
    ///   () =&gt; isMoving 捕获的是 this.isMoving 的引用，
    ///   而非构造时的值快照。每帧 Evaluate 时读取最新值，
    ///   使转换条件与输入状态实时同步。
    ///   这是 Func&lt;bool&gt; 优于序列化配置的关键：
    ///   条件可访问运行时动态数据，无需额外事件总线。
    /// </summary>
    private bool isMoving;
    
    /// <summary>
    /// 状态图构建：在 Unity 生命周期起点完成拓扑组装。
    /// 
    /// 💡 构建顺序的契约意义：
    ///   1. 创建状态实例（idle, move）→ 节点就绪
    ///   2. 注册转换（SetTransition）→ 边就绪
    ///   3. 设置初始状态（ChangeState(idle)）→ 图激活
    ///   
    ///   ChangeState(idle) 触发 idle.Enter()，
    ///   此时所有出边已注册完毕，状态机进入一致态。
    ///   若先 ChangeState 再 SetTransition，
    ///   首帧 Tick 可能错过本应存在的转换机会。
    ///   
    /// 💡 Worker 演示的独立 CRTP 用法：
    ///   w.DoWork() 验证基础 CRTP 静态分发正常工作，
    ///   与状态机共用同一套泛型机制，证明架构通用性。
    /// </summary>
    private void Start()
    {
        // 基础 CRTP 验证：静态分发调用 Worker.Work()
        var w = new Worker();
        w.DoWork();
        
        // 状态机初始化
        machine = new CharacterStateMachine();

        // 创建状态节点：CRTP 自引用在构造时即建立
        var idle = new IdleState();
        var move = new MoveState();
        
        // 注册类型安全转换边：
        //   - 目标 move 的静态类型为 MoveState，
        //     编译器验证其满足 CharacterState&lt;MoveState&gt; 约束
        //   - 条件 () =&gt; isMoving 闭包捕获 this.isMoving 引用，
        //     每帧 Evaluate 时读取最新输入状态
        //   - 转换对象不可变，注册后拓扑冻结
        idle.SetTransition(new Transition<MoveState>(move, () => isMoving));
        
        // 激活状态图：进入初始状态，触发 OnEnter
        machine.ChangeState(idle);
    }

    /// <summary>
    /// 帧循环桥接：将 Unity Update 映射至状态机 Tick。
    /// 
    /// 💡 执行顺序的因果链：
    ///   1. machine.Tick(dt) → 评估转换 / 执行当前状态 OnTick
    ///   2. isMoving = Input.anyKey → 更新下一帧的转换条件
    ///   
    ///   注意：本帧的 Tick 使用的是上一帧末尾的 isMoving 值，
    ///   因为赋值在 Tick 之后。这保证了"输入采样 → 状态响应"
    ///   之间有恰好一帧的延迟，符合 Unity 输入系统的常规语义。
    ///   若需同帧响应，应将赋值移至 Tick 之前。
    ///   
    /// 💡 Time.deltaTime 的传递：
    ///   dt 参数流入 OnTick(float dt)，使状态逻辑
    ///   与帧率解耦。CRTP 静态分发确保 dt 传递路径上
    ///   无虚调用开销，高频 Tick 保持零成本抽象。
    /// </summary>
    private void Update()
    {
        machine.Tick(Time.deltaTime);
        isMoving = Input.anyKey;
    }
}