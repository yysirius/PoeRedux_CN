using LibBundle3.Nodes;
using PoeRedux.Helpers;

namespace PoeRedux.Patches;

/// <summary>
/// Turns off weather and atmosphere layers in every area's .env file. Replaces the separate Fog, Rain, Clouds
/// and Environment Particles patches: each became a switch here.
/// </summary>
public class EnvironmentLayers : SwitchPatch
{
    public override string Id => "environment";
    public override string Name => "环境";
    public override string Description => "移除雾、雨、云等天气";

    // Every key below occurs in the .env files of both games (checked on 18 Nov 2026), and only as a key.
    public override IReadOnlyList<PatchSwitch> Switches { get; } =
    [
        new("fog", "雾", t => EnvironmentSettings.DisableKeys(t, "fog")),
        new("screenspace_fog", "屏幕雾", t => EnvironmentSettings.DisableKeys(t, "screenspace_fog")),
        new("area", "区域层", t => EnvironmentSettings.DisableKeys(t, "area")),
        new("effect_spawner", "环境特效", t => EnvironmentSettings.DisableKeys(t, "effect_spawner")),
        new("post_processing", "后处理层", t => EnvironmentSettings.DisableKeys(t, "post_processing")),
        new("rain_intensity", "雨", t => EnvironmentSettings.SetToZero(t, "rain_intensity")),
        new("clouds_intensity", "云", t => EnvironmentSettings.SetToZero(t, "clouds_intensity")),
    ];


    public override void Collect(DirectoryNode root, PatchPlan plan)
    {
        if (OnSwitches.Any())
            EnvironmentSettings.EditAll(root, plan, ApplySwitches);
    }
}

/// <summary>Turns off light layers in every area's .env file.</summary>
public class Light : SwitchPatch
{
    public override string Id => "light";
    public override string Name => "光照";
    public override string Description => "移除日光、角色光与反射光";

    public override IReadOnlyList<PatchSwitch> Switches { get; } =
    [
        new("directional_light", "日光与月光", t => EnvironmentSettings.DisableKeys(t, "directional_light")),
        new("player_light", "角色周围光照", t => EnvironmentSettings.DisableKeys(t, "player_light")),
        new("environment_mapping", "反射", t => EnvironmentSettings.DisableKeys(t, "environment_mapping")),
        new("global_illumination", "间接光", t => EnvironmentSettings.DisableKeys(t, "global_illumination")),
    ];

    public override void Collect(DirectoryNode root, PatchPlan plan)
    {
        if (OnSwitches.Any())
            EnvironmentSettings.EditAll(root, plan, ApplySwitches);
    }
}
