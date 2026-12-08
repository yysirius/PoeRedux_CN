namespace PoeRedux.ViewModels;

/// <summary>
/// What each patch changes in the game files, shown above its settings. Every file and value named here was
/// checked in both games on 18 Nov 2026, the Monster Icons ones on 4 Dec 2026.
/// </summary>
public static class PatchNotes
{
    public static string For(string patchId) => patchId switch
    {
        "color-mods" => "为选定的地图与异界石词缀行重新着色，作用于游戏内的属性描述文件。",
        "monster-hp" => "在 monster.ot 中把所有怪物的基础生命与能量护盾设为 1，使每只怪物上方显示血条。",
        "camera" => "在 character.ot 中设置初始缩放，并移除游戏自身的镜头移动。",
        "minimap" => "修改两个小地图着色器，使整张地图从一开始就可看到。",
        "monster-icons" => "为 Boss、按稀有度分类的怪物以及选定对象添加小地图图标。",
        "atlas-fog" => "清空异界图鉴战争迷雾着色器图 worldmap_fogofwar.fxgraph。",
        "environment" => "关闭所有地图 .env 文件中的天气层。",
        "light" => "关闭所有地图 .env 文件中的光照层。",
        "shadow" => "把所有地图 .env 文件中的 shadows_enabled 设为 false。",
        "post-process" => "关闭屏幕着色器 postprocessuber.hlsl 中的滤镜。",
        "particles" => "清空所有粒子文件（.pet、.trl），保留商城特效和白名单文件夹。",
        "effects" => "清空技能、增益与怪物特效（.epk、.ao），保留音效和白名单文件夹。",
        "mtx" => "清空 metadata/effects/microtransactions 下的商城特效，保留白名单文件夹。",
        "corpse" => "怪物死亡一秒后停止绘制；被复活的怪物会重新显示。",
        "delirium" => "将迷雾与灰烬对象替换为空对象。",
        "loading-screen" => "隐藏载入画面的所有元素。",
        "black-screen" => "清除游戏文件中的特效、材质与着色器，仅供测试使用。",
        _ => "",
    };
}
