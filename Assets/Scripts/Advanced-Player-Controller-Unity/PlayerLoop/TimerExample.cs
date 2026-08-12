// using System;
// using ImprovedTimers;
// using RengeGames.HealthBars;
// using UnityEngine;
//
// /// <summary>
// /// 计时器使用示例。
// /// 展示了如何实例化、配置计时器，并将其进度绑定到 UI 组件上。
// /// </summary>
// public class TimerExample : MonoBehaviour
// {
//     // UI 引用：用于显示主计时器的分段式进度条（类似披萨倒计时）
//     [SerializeField] private RadialSegmentedHealthBar radialTimer;
//     // UI 引用：用于显示子计时器的平滑百分比进度条
//     [SerializeField] private RadialSegmentedHealthBar childTimer;
//
//     // 计时器实例
//     private CountdownTimer timer, timer2;
//
//     // 配置：主计时器时长（秒）
//     [SerializeField] private float timerDuration = 10f;
//     // 配置：子计时器时长（秒）
//     [SerializeField] private float timer2Duration = 5f;
//
//     private void Start()
//     {
//         // --- 初始化主计时器 ---
//         timer = new CountdownTimer(timerDuration);
//         // 订阅事件：监听开始和结束，用于调试或逻辑触发
//         timer.OnTimerStart += () => Debug.Log("Timer started");
//         timer.OnTimerStop += () => Debug.Log("Timer stopped");
//         // 启动计时器（注册到 TimerManager）
//         timer.Start();
//         
//         // --- 初始化子计时器 ---
//         timer2 = new CountdownTimer(timer2Duration);
//         timer2.OnTimerStart += () => Debug.Log("Timer2 started");
//         timer2.OnTimerStop += () => Debug.Log("Timer2 stopped");
//         timer2.Start();
//     }
//
//     private void Update()
//     {
//         // --- 更新主计时器 UI（分段式） ---
//         // 计算总段数（例如 10秒 = 10 个分段）
//         var maxSegments = Mathf.CeilToInt(timerDuration);
//         // 根据当前进度计算剩余段数
//         var segmentsToShow = Mathf.CeilToInt(timer.Progress * maxSegments);
//         
//         // 设置血条的总分段数
//         radialTimer.SetSegmentCount(maxSegments);
//         // 设置“已移除”的段数（通过总时长减去剩余段数来计算）
//         radialTimer.SetRemovedSegments(timerDuration - segmentsToShow);
//         
//         // --- 更新子计时器 UI（平滑百分比） ---
//         // 设置为单段，使其看起来像一个平滑的圆环
//         childTimer.SetSegmentCount(1);
//         // 直接设置百分比（0 到 1）
//         childTimer.SetPercent(timer2.Progress);
//     }
//
//     /// <summary>
//     /// 组件销毁时清理资源。
//     /// 必须调用 Dispose 以确保计时器从全局管理器中移除，防止内存泄漏。
//     /// </summary>
//     private void OnDestroy()
//     {
//         timer.Dispose();
//         timer2.Dispose();
//     }
// }

