using UnityEngine;

/// <summary>
/// CRTP 基类：通过自引用泛型约束实现编译期静态分发。
/// 
/// 💡 CRTP 核心机制：
///   where TDerived : Base&lt;TDerived&gt; 约束使 TDerived 在编译期
///   被限定为 Base&lt;TDerived&gt; 的派生类型，
///   基类因此获得对具体派生类型的静态知识。
///   ((TDerived)this).Work() 不是向下转型，
///   而是编译器已验证的类型安全上溯——
///   TDerived 必定包含 Work() 的实现。
///   
/// 💡 与虚方法的本质区别：
///   virtual/override 通过 vtable 在运行时解析目标方法，
///   每次调用产生间接跳转 + 可能的缓存未命中；
///   CRTP 的 ((TDerived)this).Work() 在 JIT/AOT 编译时
///   直接内联或直调派生类方法，无运行时解析开销。
///   在 Unity IL2CPP 后端下，此调用通常被优化为直接函数调用。
/// </summary>
abstract class Base<TDerived> where TDerived : Base<TDerived> {
    /// <summary>
    /// 公共接口入口：将调用静态转发至派生类实现。
    /// 
    /// 💡 非虚方法的类型安全保证：
    ///   DoWork() 本身不是 virtual，不可被 override，
    ///   派生类只能通过实现 Work() 参与多态。
    ///   这使"接口契约"与"扩展点"分离：
    ///   DoWork 是不可变的协议骨架，
    ///   Work 是可替换的行为插槽。
    ///   调用方持有 Base&lt;T&gt; 引用时，
    ///   编译器确保 T 满足自引用约束，
    ///   无需运行时类型检查。
    /// </summary>
    public void DoWork()
    {
        // 静态分发点：编译器已知 TDerived 的具体类型，
        // 此调用等价于直接调用 TDerived.Work()，
        // 不经过虚方法表。
        // 注意：此处 this 的运行时类型必定是 TDerived，
        // 因为 TDerived : Base<TDerived> 约束保证了
        // 任何 Base<T> 实例的实际类型都是 T 本身。
        ((TDerived)this).Work();
    }
    
    /// <summary>
    /// 派生类扩展点：protected abstract 强制实现。
    /// 
    /// 💡 protected 而非 public 的封装意义：
    ///   Work() 是 CRTP 的内部协作原语，
    ///   外部调用者只应通过 DoWork() 访问行为。
    ///   这防止了绕过静态分发直接调用 Work()，
    ///   保持了 CRTP 协议的完整性。
    ///   abstract 确保每个 TDerived 必须提供实现，
    ///   否则编译失败——类型系统在构造阶段即拒绝不完整派生。
    /// </summary>
    protected abstract void Work();
}

/// <summary>
/// CRTP 派生类：自引用泛型参数的具体化。
/// 
/// 💡 Worker : Base&lt;Worker&gt; 的自指语义：
///   类型参数 = 自身类型，形成递归类型定义。
///   这不是无限递归：编译器在有限步骤内验证
///   Worker 满足 Base&lt;Worker&gt; 的约束（Worker 继承自 Base&lt;Worker&gt;）。
///   该约束在编译期建立双向绑定：
///     - Base&lt;Worker&gt; 知道 TDerived = Worker；
///     - Worker 知道其基类参数化为自己。
///   这使得 ((TDerived)this) 在 Worker 上下文中
///   等价于 (Worker)this，且编译器证明其安全性。
///   
/// 💡 Unity 应用场景映射：
///   状态机中 Base&lt;TState&gt; 定义 Enter/Exit/Update 骨架，
///   各状态类 StateIdle : Base&lt;StateIdle&gt; 提供具体行为；
///   组件系统中 Base&lt;TComponent&gt; 定义序列化/初始化协议，
///   具体组件通过 CRTP 获得零开销的类型特定逻辑。
///   共同特征：高频调用路径上消除虚调用，
///   同时保持面向对象的代码组织结构。
/// </summary>
class Worker : Base<Worker>
{
    /// <summary>
    /// 具体行为实现：编译期绑定至 Base&lt;Worker&gt;.DoWork()。
    /// 当调用 worker.DoWork() 时，JIT/AOT 直接将此方法
    /// 作为 ((Worker)this).Work() 的目标，
    /// 无 vtable 查找、无运行时类型判断。
    /// </summary>
    protected override void Work()
    {
        Debug.Log("#Worker# is doing work.");
    }
}