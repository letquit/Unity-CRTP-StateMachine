using System.Collections.Generic;

namespace ImprovedTimers
{
    /// <summary>
    /// 计时器管理器。
    /// 负责集中管理所有活跃的计时器实例，并在每一帧统一驱动它们更新。
    /// 该类被 TimerBootstrapper 注入到 Unity 的 PlayerLoop 中。
    /// </summary>
    public static class TimerManager
    {
        // 存储所有已注册的计时器。
        // 使用静态列表确保全局唯一，且不需要依附于任何 GameObject。
        private static readonly List<Timer> timers = new();

        /// <summary>
        /// 注册计时器。
        /// 当计时器启动时调用，将其加入更新列表。
        /// </summary>
        public static void RegisterTimer(Timer timer) => timers.Add(timer);

        /// <summary>
        /// 注销计时器。
        /// 当计时器停止或销毁时调用，将其从更新列表中移除。
        /// </summary>
        public static void DeregisterTimer(Timer timer) => timers.Remove(timer);

        /// <summary>
        /// 更新所有计时器。
        /// 此方法由 PlayerLoop 每一帧自动调用。
        /// </summary>
        public static void UpdateTimers()
        {
            // 关键点：创建列表的副本进行遍历。
            // 原因：防止在遍历过程中，某个计时器的 Tick() 内部调用了 Stop() -> DeregisterTimer()，
            // 从而导致“集合被修改”的异常 (InvalidOperationException)。
            foreach (var timer in new List<Timer>(timers))
            {
                timer.Tick();
            }
        }

        /// <summary>
        /// 清空所有计时器。
        /// 主要用于编辑器退出播放模式时的数据清理。
        /// </summary>
        public static void Clear() => timers.Clear();
    }
}