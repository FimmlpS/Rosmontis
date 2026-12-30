using BaseLib.Config;

namespace Rosmontisa.Scripts;

/// <summary>
/// Rosmontis 的 mod 配置。配置落在 mod_configs/Rosmontisa.cfg（文件名取命名空间根 Rosmontis）。
/// </summary>
public class RosmontisModConfig : SimpleModConfig
{
    /// <summary>
    /// 迷迭香的皮肤索引（0 默认 / 1 拥抱新生 / 2 轻盈一梦）。
    /// 在角色选择界面用左右箭头切换，跨重启、跨 SL 读档保留；
    /// 不在设置界面里露出来，避免玩家直接填出越界值。
    /// </summary>
    [ConfigHideInUI]
    [ConfigSlider(0, 2, 1)]
    public static int SkinIndex { get; set; }
}
