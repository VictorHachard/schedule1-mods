using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.GameTime;
using Il2CppScheduleOne.Water;
using UnityEngine;

namespace HighTide;

/// <summary>
/// The game ships a second ocean, finished but switched off. This turns it on in place of the flat one,
/// and mends what kept it from being used: it flooded two tunnels of the sewers.
/// </summary>
internal static class Sea
{
    private const string Path = "Map/StylizedWater2_Ocean", NewName = "Ocean", CutoutName = "HighTide cutout";
    private const float NightReflection = 0.1f, NightFoam = 0.5f;
    /// <summary>A little rougher than the game has it: the sun leaves a trail on the water instead of a dot.</summary>
    private const float SunTrail = 0.7f;
    private static readonly int Reflection = Shader.PropertyToID("_ReflectionStrength"), Foam = Shader.PropertyToID("_FoamColor"),
        Smoothness = Shader.PropertyToID("_Smoothness");

    /// <summary>
    /// Tunnels lower than the sea that the game's own cutout doesn't reach, as world X and Z. Only land above them.
    /// </summary>
    private static readonly (Vector2 Min, Vector2 Max)[] Tunnels =
    {
        (new(-36f, 69f), new(-13f, 99f)),
        (new(-57f, 87f), new(-34f, 96f)),
    };

    private static Renderer? _old;
    private static OceanClipmap? _new;
    private static bool _on, _gaveUp;
    // The material belongs to the game and outlives the scene: its own values are kept to be put back.
    private static Material? _material;
    private static float _reflection, _smoothness, _daylight;
    private static Color _foam;

    public static void Leave()
    {
        RestoreMaterial();
        _old = null;
        _new = null;
        _on = _gaveUp = false;
    }

    public static void Tick()
    {
        if (_gaveUp || !Find()) return;
        if (Mod.On != _on) Set(Mod.On);
        if (!_on) return;
        // The game itself says when the current quality level can't draw it.
        if (OceanClipmap._warnedMissingFeature)
        {
            Mod.Log.Warning("This game version can't draw the new ocean: the usual one is back.");
            Set(false);
            _gaveUp = true;
            return;
        }
        Light();
    }

    private static bool Find()
    {
        if (_old != null && _new != null) return true;
        var root = GameObject.Find(Path);
        var ocean = root == null ? null : root.transform.Find(NewName);
        _old = root == null ? null : root.GetComponent<Renderer>();
        _new = ocean == null ? null : ocean.GetComponent<OceanClipmap>();
        return _old != null && _new != null && _new._material != null;
    }

    private static void Set(bool on)
    {
        if (on) CutTunnels();
        _new!.gameObject.SetActive(on);
        _old!.enabled = !on;
        _on = on;
        if (on) KeepMaterial(); else RestoreMaterial();
    }

    private static void CutTunnels()
    {
        var parent = _new!.transform;
        if (parent.Find(CutoutName) != null) return;
        foreach (var (min, max) in Tunnels)
        {
            var cutout = new GameObject(CutoutName);
            // Placed before the component is added: the game reads it once.
            cutout.transform.position = new Vector3((min.x + max.x) / 2f, parent.position.y, (min.y + max.y) / 2f);
            cutout.transform.localScale = new Vector3(max.x - min.x, 20f, max.y - min.y);
            cutout.transform.SetParent(parent, true);
            cutout.AddComponent<OceanCutoutVolume>();
        }
        OceanCutouts.MarkDirty();
    }

    private static void KeepMaterial()
    {
        _material = _new!._material;
        _reflection = _material.GetFloat(Reflection);
        _foam = _material.GetColor(Foam);
        _smoothness = _material.GetFloat(Smoothness);
        _material.SetFloat(Smoothness, SunTrail);
        _daylight = -1f;
    }

    private static void RestoreMaterial()
    {
        if (_material != null)
        {
            _material.SetFloat(Reflection, _reflection);
            _material.SetColor(Foam, _foam);
            _material.SetFloat(Smoothness, _smoothness);
        }
        _material = null;
    }

    private static void Light()
    {
        if (_material == null || !NetworkSingleton<TimeManager>.InstanceExists) return;
        float daylight = Rules.Daylight(NetworkSingleton<TimeManager>.Instance.CurrentTime);
        if (Mathf.Approximately(daylight, _daylight)) return;
        _daylight = daylight;
        _material.SetFloat(Reflection, Rules.Dim(_reflection, NightReflection, daylight));
        float foam = Rules.Dim(1f, NightFoam, daylight);
        _material.SetColor(Foam, new Color(_foam.r * foam, _foam.g * foam, _foam.b * foam, _foam.a));
    }
}
