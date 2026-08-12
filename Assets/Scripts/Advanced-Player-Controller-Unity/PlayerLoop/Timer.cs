using System;
using UnityEngine;

namespace ImprovedTimers
{
    /// <summary>
    /// 倒计时计时器。
    /// 从指定时间倒数至 0，并在结束时自动停止。
    /// </summary>
    public class CountdownTimer : Timer
    {
        // 构造函数：传入倒计时的初始时长（秒）
        public CountdownTimer(float value) : base(value)
        {
        }

        /// <summary>
        /// 每一帧执行的逻辑（由 TimerManager 调用）。
        /// </summary>
        public override void Tick()
        {
            // 如果计时器正在运行且时间未耗尽，则扣除时间
            if (IsRunning && CurrentTime > 0)
            {
                CurrentTime -= Time.deltaTime;
            }

            // 如果时间耗尽，自动停止
            if (IsRunning && CurrentTime <= 0)
            {
                Stop();
            }
        }

        /// <summary>
        /// 判断倒计时是否结束。
        /// </summary>
        public override bool IsFinished => CurrentTime <= 0;
    }

    /// <summary>
    /// 计时器抽象基类。
    /// 实现了 IDisposable 模式，确保计时器在销毁时能自动从管理器中移除，防止内存泄漏。
    /// </summary>
    public abstract class Timer : IDisposable
    {
        // 当前剩余时间（秒）
        public float CurrentTime { get; protected set; }

        // 是否正在运行
        public bool IsRunning { get; private set; }

        // 初始设定的时间
        protected float initialTime;

        /// <summary>
        /// 获取当前进度（0 到 1 之间）。
        /// 常用于 UI 进度条显示。
        /// </summary>
        public float Progress => Mathf.Clamp(CurrentTime / initialTime, 0, 1);

        // 计时器开始事件
        public Action OnTimerStart = delegate { };

        // 计时器结束事件
        public Action OnTimerStop = delegate { };

        // 受保护的构造函数，强制子类传入初始时间
        protected Timer(float value)
        {
            initialTime = value;
        }

        /// <summary>
        /// 启动计时器。
        /// 重置时间并注册到全局管理器中。
        /// </summary>
        public void Start()
        {
            CurrentTime = initialTime;
            if (!IsRunning)
            {
                IsRunning = true;
                TimerManager.RegisterTimer(this);
                OnTimerStart.Invoke();
            }
        }

        /// <summary>
        /// 停止计时器。
        /// 从全局管理器中注销。
        /// </summary>
        public void Stop()
        {
            if (IsRunning)
            {
                IsRunning = false;
                TimerManager.DeregisterTimer(this);
                OnTimerStop.Invoke();
            }
        }

        // 抽象方法：子类必须实现具体的更新逻辑（如倒计时、正计时等）
        public abstract void Tick();

        // 抽象属性：子类必须定义“完成”的条件
        public abstract bool IsFinished { get; }

        // 恢复运行（不重置时间）
        public void Resume() => IsRunning = true;

        // 暂停运行（不重置时间）
        public void Pause() => IsRunning = false;

        // 重置时间为初始值
        public virtual void Reset() => CurrentTime = initialTime;

        // 重置并修改初始时间
        public virtual void Reset(float newTime)
        {
            initialTime = newTime;
            Reset();
        }

        // --- 资源管理 (IDisposable) ---

        private bool disposed;

        // 析构函数：作为最后一道防线，防止忘记手动调用 Dispose
        ~Timer()
        {
            Dispose(false);
        }

        /// <summary>
        /// 手动释放资源。
        /// 使用者应在不再需要计时器时调用此方法。
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            // 告诉垃圾回收器不需要再调用析构函数，优化性能
            GC.SuppressFinalize(this);
        }

        // 核心释放逻辑
        protected virtual void Dispose(bool disposing)
        {
            if (disposed) return;

            // 如果是手动调用 Dispose，则从管理器中移除自身
            if (disposing)
            {
                TimerManager.DeregisterTimer(this);
            }

            disposed = true;
        }
    }
}