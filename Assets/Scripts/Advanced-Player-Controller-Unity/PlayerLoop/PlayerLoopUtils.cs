using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.LowLevel;

namespace UnityUtils.LowLevel
{
    /// <summary>
    /// PlayerLoop 工具类。
    /// 提供递归方法来操作 Unity 的 PlayerLoopSystem 树状结构，
    /// 简化了插入、移除和打印循环系统的过程。
    /// </summary>
    public static class PlayerLoopUtils
    {
        /// <summary>
        /// 从 PlayerLoop 树中移除指定的系统。
        /// </summary>
        /// <typeparam name="T">搜索的目标阶段类型（通常用于递归匹配）</typeparam>
        /// <param name="loop">当前的 PlayerLoopSystem 引用</param>
        /// <param name="systemToRemove">要移除的系统实例</param>
        public static void RemoveSystem<T>(ref PlayerLoopSystem loop, in PlayerLoopSystem systemToRemove)
        {
            // 如果没有子系统列表，则无法移除，直接返回
            if (loop.subSystemList == null) return;

            // 将固定的数组转换为可修改的 List，以便进行增删操作
            var playerLoopSystemList = new List<PlayerLoopSystem>(loop.subSystemList);

            // 遍历当前层级的所有子系统
            for (int i = 0; i < playerLoopSystemList.Count; ++i)
            {
                // 通过比对类型和委托引用来确认是否是目标系统
                if (playerLoopSystemList[i].type == systemToRemove.type &&
                    playerLoopSystemList[i].updateDelegate == systemToRemove.updateDelegate)
                {
                    // 找到目标，从列表中移除
                    playerLoopSystemList.RemoveAt(i);
                    // 将修改后的 List 转回数组并赋值给 loop
                    loop.subSystemList = playerLoopSystemList.ToArray();
                    // 注意：这里没有 break，以防有重复注册的情况（虽然通常不应重复）
                }
            }

            // 递归处理：遍历子系统的子系统，确保深层嵌套的系统也能被找到并移除
            HandleSubSystemLoopForRemoval<T>(ref loop, systemToRemove);
        }

        /// <summary>
        /// 递归辅助方法：遍历子节点以寻找并移除系统。
        /// </summary>
        static void HandleSubSystemLoopForRemoval<T>(ref PlayerLoopSystem loop, in PlayerLoopSystem systemToRemove)
        {
            if (loop.subSystemList == null) return;

            // 遍历所有子节点
            for (int i = 0; i < loop.subSystemList.Length; ++i)
            {
                // 对每个子节点递归调用 RemoveSystem
                RemoveSystem<T>(ref loop.subSystemList[i], systemToRemove);
            }
        }

        /// <summary>
        /// 将系统插入到 PlayerLoop 的指定位置。
        /// </summary>
        /// <typeparam name="T">目标父节点的类型（例如 typeof(Update)）</typeparam>
        /// <param name="loop">当前的 PlayerLoopSystem 引用</param>
        /// <param name="systemToInsert">要插入的系统</param>
        /// <param name="index">插入的索引位置</param>
        /// <returns>是否插入成功</returns>
        public static bool InsertSystem<T>(ref PlayerLoopSystem loop, in PlayerLoopSystem systemToInsert, int index)
        {
            // 如果当前节点类型不是目标类型 T，则尝试去子节点中查找
            if (loop.type != typeof(T)) return HandleSubSystemLoop<T>(ref loop, systemToInsert, index);

            // 找到了目标节点（例如 Update 阶段），开始插入逻辑

            var playerLoopSystemList = new List<PlayerLoopSystem>();
            // 如果当前已有子系统，先加入列表
            if (loop.subSystemList != null) playerLoopSystemList.AddRange(loop.subSystemList);

            // 在指定索引处插入新系统
            playerLoopSystemList.Insert(index, systemToInsert);

            // 更新 subSystemList
            loop.subSystemList = playerLoopSystemList.ToArray();
            return true;
        }

        /// <summary>
        /// 递归辅助方法：遍历子节点以寻找目标类型 T 并插入系统。
        /// </summary>
        static bool HandleSubSystemLoop<T>(ref PlayerLoopSystem loop, in PlayerLoopSystem systemToInsert, int index)
        {
            if (loop.subSystemList == null) return false;

            // 遍历所有子节点
            for (int i = 0; i < loop.subSystemList.Length; ++i)
            {
                // 递归调用 InsertSystem
                // 如果插入成功（返回 true），则直接向上返回 true，结束搜索
                if (!InsertSystem<T>(ref loop.subSystemList[i], in systemToInsert, index)) continue;
                return true;
            }

            return false;
        }

        /// <summary>
        /// 打印当前的 PlayerLoop 结构到控制台，用于调试。
        /// </summary>
        public static void PrintPlayerLoop(PlayerLoopSystem loop)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Unity Player Loop");

            // 遍历顶层子系统
            foreach (PlayerLoopSystem subSystem in loop.subSystemList)
            {
                PrintSubSystem(subSystem, sb, 0);
            }

            Debug.Log(sb.ToString());
        }

        /// <summary>
        /// 递归打印子系统，通过缩进展示层级结构。
        /// </summary>
        /// <param name="system">当前系统</param>
        /// <param name="sb">字符串构建器</param>
        /// <param name="level">当前层级深度（用于缩进）</param>
        static void PrintSubSystem(PlayerLoopSystem system, StringBuilder sb, int level)
        {
            // 根据层级添加空格缩进，然后添加系统类型名称
            sb.Append(' ', level * 2).AppendLine(system.type.ToString());

            // 如果没有子系统，则结束当前分支的打印
            if (system.subSystemList == null || system.subSystemList.Length == 0) return;

            // 递归打印子节点，层级 +1
            foreach (PlayerLoopSystem subSystem in system.subSystemList)
            {
                PrintSubSystem(subSystem, sb, level + 1);
            }
        }
    }
}