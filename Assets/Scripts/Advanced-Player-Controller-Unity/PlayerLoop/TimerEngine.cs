#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityUtils.LowLevel;

namespace ImprovedTimers
{
    /// <summary>
    /// 计时器系统的引导程序。
    /// 负责在引擎启动时自动将 TimerManager 注入到 Unity 的 PlayerLoop 中，
    /// 从而实现不依赖 MonoBehaviour 的高性能计时器更新。
    /// </summary>
    internal static class TimerBootstrapper
    {
        // 存储注入的 PlayerLoop 系统引用，用于后续的移除操作
        private static PlayerLoopSystem timerSystem;

        /// <summary>
        /// 初始化方法。
        /// 利用 RuntimeInitializeOnLoadMethod 特性，在程序集加载后自动执行，无需手动挂载脚本。
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        internal static void Initialize()
        {
            // 获取当前 Unity 引擎的主循环结构
            PlayerLoopSystem currentPlayerLoop = PlayerLoop.GetCurrentPlayerLoop();

            // 尝试将 TimerManager 插入到 Update 循环的索引 0 位置（即 Update 阶段的最开始）
            if (!InsertTimerManager<Update>(ref currentPlayerLoop, 0))
            {
                Debug.LogWarning(
                    "Improved Timers not initialized, unable to register TimerManager into the Update loop.");
                return;
            }

            // 应用修改后的循环结构到引擎
            PlayerLoop.SetPlayerLoop(currentPlayerLoop);
            // 打印当前的循环结构（通常用于调试，确认注入是否成功）
            PlayerLoopUtils.PrintPlayerLoop(currentPlayerLoop);

            // --- 编辑器专用逻辑 ---
#if UNITY_EDITOR
            // 移除旧的事件监听（防止重复挂载）
            EditorApplication.playModeStateChanged -= OnPlayModeState;
            // 添加新的事件监听，用于处理退出播放模式时的清理工作
            EditorApplication.playModeStateChanged += OnPlayModeState;

            // 定义局部函数，处理播放模式状态变化
            static void OnPlayModeState(PlayModeStateChange state)
            {
                // 当退出播放模式时执行清理
                if (state == PlayModeStateChange.ExitingPlayMode)
                {
                    // 获取当前循环
                    PlayerLoopSystem currentPlayerLoop = PlayerLoop.GetCurrentPlayerLoop();
                    // 从循环中移除我们注入的 TimerManager
                    RemoveTimerManager<Update>(ref currentPlayerLoop);
                    // 应用还原后的循环
                    PlayerLoop.SetPlayerLoop(currentPlayerLoop);

                    // 清空计时器管理器的静态数据，防止下次播放时数据残留
                    TimerManager.Clear();
                }
            }
#endif
        }

        /// <summary>
        /// 从 PlayerLoop 中移除计时器系统。
        /// </summary>
        /// <typeparam name="T">插入的目标阶段（如 Update）</typeparam>
        /// <param name="loop">当前的 PlayerLoop 引用</param>
        static void RemoveTimerManager<T>(ref PlayerLoopSystem loop)
        {
            // 调用工具类移除指定的系统
            PlayerLoopUtils.RemoveSystem<T>(ref loop, in timerSystem);
        }

        /// <summary>
        /// 构建并插入计时器系统到 PlayerLoop 中。
        /// </summary>
        /// <typeparam name="T">插入的目标阶段（如 Update）</typeparam>
        /// <param name="loop">当前的 PlayerLoop 引用</param>
        /// <param name="index">插入的位置索引，0 代表该阶段的最开始</param>
        /// <returns>是否插入成功</returns>
        static bool InsertTimerManager<T>(ref PlayerLoopSystem loop, int index)
        {
            // 定义新的 PlayerLoopSystem 结构
            timerSystem = new PlayerLoopSystem()
            {
                type = typeof(TimerManager), // 系统类型标识，用于调试和查找
                updateDelegate = TimerManager.UpdateTimers, // 核心：绑定每一帧需要执行的静态方法
                subSystemList = null // 没有子系统
            };

            // 调用工具类将系统插入到指定位置
            return PlayerLoopUtils.InsertSystem<T>(ref loop, in timerSystem, index);
        }
    }
}