// DynamiteCharge.cs - A stick of dynamite set down in the world (D-100). Hover: "Dynamite - [E] Light the ...

using GunPowdered.Core;
using GunPowdered.Features.Dynamite.Domain;
using GunPowdered.Features.Skilling.Domain;
using GunPowdered.Features.Skilling.Infrastructure;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Dynamite.Infrastructure;

/// <summary>
///     A stick of dynamite set down in the world (D-100). Hover: "Dynamite - [E] Light the fuse (hold a Torch)". Use
///     with a Torch in hand lights it (like the hand cannon's fuse); the time it was lit and who lit it go into the
///     stick's ZDO, so every client shows the burning fuse and the owner of the stick sets off the blast after
///     <see cref="DynamiteRules.FuseSeconds" />. A stick that is not lit stays where it is (saved with the world).
/// </summary>
internal sealed class DynamiteCharge : MonoBehaviour, Hoverable, Interactable
{
    internal const string LitKey = "gp_dyn_lit", LighterKey = "gp_dyn_lighter", FuseKey = "gp_dyn_fuse";
    private const string LightRpc = "GP_DynamiteLight";
    private const float SparkEvery = 0.35f;
    private const int FuseSoundEvery = 3;
    private static readonly string[] SparkEffects = { "vfx_torch_hit", DynamiteSetup.QuietFuseSound };

    /// <summary>
    ///     The charge prefab this one was made from (DynamiteSetup.ChargeKind): the stick or the Deep North Dynamite
    ///     Pack. Serialized, so clones keep it.
    /// </summary>
    internal string m_kindId = DynamiteSetup.StickId;

    private bool _blown;
    private float _nextSpark, _nextTimer;

    private ZNetView _nview;

    // D-158: the light red sparkle of a placed, unlit stick (DynamiteSetup.AddSparkle) - every client hides it once the
    // fuse burns
    private Transform _sparkle;
    private bool _sparkleChecked;

    // D-149 (user 2026-11-21: "dynamite burning sound is loud, too loud"): the crackle (DynamiteSetup.QuietFuseSound,
    // quieter) on every third spark
    private int _sparks;

    private DynamiteSetup.ChargeKind Kind => DynamiteSetup.KindOfCharge(m_kindId);

    /// <summary>How many blasts this client set off, and where the last one was (test hooks).</summary>
    internal static int Blasts { get; private set; }

    internal static Vector3 LastBlast { get; private set; }

    /// <summary>When the stick was lit (game seconds), or -1 when it is not burning.</summary>
    internal double LitAt => _nview != null && _nview.IsValid() ? _nview.GetZDO().GetLong(LitKey, -1L) / 1000d : -1d;

    internal bool IsLit => LitAt >= 0d;

    /// <summary>
    ///     D-157: this stick's fuse (s), set by the lighter's Explosives skill; the old 4 s for a stick lit before the
    ///     skill existed.
    /// </summary>
    internal float Fuse => _nview != null && _nview.IsValid()
        ? _nview.GetZDO().GetFloat(FuseKey, DynamiteRules.FuseSeconds)
        : DynamiteRules.FuseSeconds;

    /// <summary>The text the local player last saw on screen for a burning pack (test hooks), and how often it was
    /// shown.</summary>
    internal static string LastTimerText { get; private set; }

    internal static int TimerShows { get; private set; }

    private void Awake()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteCharge.Awake - tick {System.Environment.TickCount}");
        }

        _nview = GetComponent<ZNetView>();
        if (_nview != null && _nview.GetZDO() != null)
        {
            _nview.Register<long, float>(LightRpc, RPC_Light);
        }
    }

    private void Update()
    {
        if (_blown || _nview == null || !_nview.IsValid())
        {
            if (RuleLog.Due("DynamiteCharge.Update:126", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteCharge.Update:126", RuleLog.StatusSeconds,
                    $"DynamiteCharge.Update: returns because _blown || _nview == null || !_nview.IsValid() (line " +
                        $"126) - _blown={RuleLog.Shown(_blown)}, _nview={RuleLog.Shown(_nview)}");
            }

            return;
        }

        Countdown();
        UpdateSparkle();
        if (!_nview.IsOwner())
        {
            if (RuleLog.Due("DynamiteCharge.Update:129", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteCharge.Update:129", RuleLog.StatusSeconds,
                    $"DynamiteCharge.Update: returns because !_nview.IsOwner() (line 129) - tick " +
                        $"{System.Environment.TickCount}");
            }

            return;
        }

        double lit = LitAt;
        if (lit < 0d)
        {
            if (RuleLog.Due("DynamiteCharge.Update:131", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteCharge.Update:131", RuleLog.StatusSeconds,
                    $"DynamiteCharge.Update: returns because lit < 0d (line 131) - tick " +
                        $"{System.Environment.TickCount}");
            }

            return;
        }

        double now = Now();

        if (RuleLog.IsOn())
        {
            ModLog.Every("dynamite-fuse", 1f,
                "DynamiteCharge: fuse at " + transform.position.ToString("0.0") + ", " +
                DynamiteRules.FuseLeft(lit, now, Fuse).ToString("0.0") + " s left");
        }

        if (Time.time >= _nextSpark)
        {
            _nextSpark = Time.time + SparkEvery;
            Sparks();
        }

        if (DynamiteRules.Blows(lit, now, Fuse))
        {
            Blow();
        }
    }

    public string GetHoverName()
    {
        string getHoverNameResult = Kind.Name;
        if (RuleLog.Due("DynamiteCharge.GetHoverName:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteCharge.GetHoverName:1", RuleLog.StatusSeconds,
                $"DynamiteCharge.GetHoverName: returns {RuleLog.Shown(getHoverNameResult)}");
        }

        return getHoverNameResult;
    }

    public float GetHoverOffset()
    {
        if (RuleLog.Due("DynamiteCharge.GetHoverOffset:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteCharge.GetHoverOffset:3", RuleLog.StatusSeconds,
                $"DynamiteCharge.GetHoverOffset: returns 0.2f - tick {System.Environment.TickCount}");
        }

        return 0.2f;
    }

    public string GetHoverText()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteCharge.GetHoverText - tick {System.Environment.TickCount}");
        }

        if (IsLit)
        {
            string getHoverTextResult = Kind.Name + "\n" + DynamiteRules.Burning + " (" +
                   DynamiteRules.FuseLeft(LitAt, Now(), Fuse).ToString("0.0") + " s)";
            if (RuleLog.Due("DynamiteCharge.GetHoverText:4", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteCharge.GetHoverText:4", RuleLog.StatusSeconds,
                    $"DynamiteCharge.GetHoverText: returns {RuleLog.Shown(getHoverTextResult)} because IsLit");
            }

            return getHoverTextResult;
        }

        string localize =
            Localization.instance.Localize(Kind.Name +
                                           "\n[<color=yellow><b>$KEY_Use</b></color>] Light the fuse (hold a Torch)");
        if (RuleLog.Due("DynamiteCharge.GetHoverText:82", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteCharge.GetHoverText:82", RuleLog.StatusSeconds,
                $"DynamiteCharge.GetHoverText: returns {localize} (line 82)");
        }

        return localize;
    }

    public bool Interact(Humanoid user, bool hold, bool alt)
    {
        if (RuleLog.Due("DynamiteCharge.Interact", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteCharge.Interact", RuleLog.StatusSeconds,
                $"DynamiteCharge.Interact(user={RuleLog.Shown(user)}, hold={RuleLog.Shown(hold)}, " +
                    $"alt={RuleLog.Shown(alt)})");
        }

        return !hold && Light(user) == null;
    }

    public bool UseItem(Humanoid user, ItemDrop.ItemData item)
    {
        if (RuleLog.Due("DynamiteCharge.UseItem:6", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteCharge.UseItem:6", RuleLog.StatusSeconds,
                $"DynamiteCharge.UseItem: returns false - user={RuleLog.Shown(user)}, item={RuleLog.Shown(item)}");
        }

        return false;
    }

    private void UpdateSparkle()
    {
        if (!_sparkleChecked)
        {
            _sparkle = transform.Find(DynamiteSetup.SparkleName);
            _sparkleChecked = true;
        }

        if (_sparkle == null)
        {
            if (RuleLog.Due("DynamiteCharge.UpdateSparkle:none", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteCharge.UpdateSparkle:none", RuleLog.StatusSeconds,
                    $"DynamiteCharge.UpdateSparkle: no sparkle - returns - tick {System.Environment.TickCount}");
            }

            return;
        }

        bool show = !IsLit;
        if (_sparkle.gameObject.activeSelf == show)
        {
            if (RuleLog.Due("DynamiteCharge.UpdateSparkle:same", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteCharge.UpdateSparkle:same", RuleLog.StatusSeconds,
                    $"DynamiteCharge.UpdateSparkle: unchanged - returns - tick {System.Environment.TickCount}");
            }

            return;
        }

        _sparkle.gameObject.SetActive(show);
        ModLog.Verbose("DynamiteCharge: sparkle " + (show ? "shown" : "hidden (fuse lit)") + " at " +
                       transform.position.ToString("0.0"));
    }

    /// <summary>D-158 test hooks: whether the light red sparkle shows now, and its colour.</summary>
    internal string SparkleReport()
    {
        Transform s = transform.Find(DynamiteSetup.SparkleName);
        ParticleSystem ps = s != null ? s.GetComponent<ParticleSystem>() : null;
        string r = ps == null
            ? "sparkle none"
            : "sparkle " + (s.gameObject.activeInHierarchy ? "shown" : "hidden") + ", playing " + ps.isPlaying +
              ", colour " + ps.main.startColor.color.ToString("0.00");
        ModLog.Verbose("DynamiteCharge.SparkleReport: returns " + r);
        return r;
    }

    /// <summary>
    ///     Lights the fuse for this user. Expected outcome: null when it now burns, otherwise why not (also told on
    ///     screen).
    /// </summary>
    internal string Light(Humanoid user)
    {
        if (_nview == null || !_nview.IsValid() || user == null)
        {
            if (RuleLog.Due("DynamiteCharge.Light:96", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteCharge.Light:96", RuleLog.StatusSeconds,
                    "DynamiteCharge.Light: returns \"no stick\" because _nview == null || !_nview.IsValid() || user " +
                        "== null (line 96)");
            }

            return "no stick";
        }

        string why = DynamiteRules.WhyNotLight(IsLit, TorchInHand(user));
        if (why != null)
        {
            user.Message(MessageHud.MessageType.Center, why);
            string lightResult = why;
            if (RuleLog.Due("DynamiteCharge.Light:101", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteCharge.Light:101", RuleLog.StatusSeconds,
                    $"DynamiteCharge.Light: returns {lightResult} (line 101)");
            }

            return lightResult;
        }

        var p = user as Player;
        // D-157: the lighter's Explosives skill sets the fuse (5 s at level 0 .. 3 s at level 100); skills live on the
        // lighter's client, so it is sent along
        float fuse = SkillRules.DynamiteFuseSeconds(GunSkills.Level(user, GunSkills.Explosives));
        _nview.InvokeRPC(LightRpc, p != null ? p.GetPlayerID() : 0L, fuse);
        GunSkills.Raise(user, GunSkills.Explosives, SkillRules.GainLight);
        user.Message(MessageHud.MessageType.Center, DynamiteRules.Burning);
        ModLog.Info("DynamiteCharge: " + Kind.Name + " lit at " + transform.position.ToString("0.0") + ", fuse " +
                    fuse.ToString("0.00") + " s (Explosives skill)");
        return null;
    }

    private void RPC_Light(long sender, long playerId, float fuse)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"DynamiteCharge.RPC_Light(sender={RuleLog.Shown(sender)}, playerId={RuleLog.Shown(playerId)}, " +
                    $"fuse={fuse})");
        }

        if (!_nview.IsOwner() || IsLit)
        {
            if (RuleLog.Due("DynamiteCharge.RPC_Light:7", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteCharge.RPC_Light:7", RuleLog.StatusSeconds,
                    $"DynamiteCharge.RPC_Light: returns because !_nview.IsOwner() || IsLit - " +
                        $"sender={RuleLog.Shown(sender)}, playerId={RuleLog.Shown(playerId)}, " +
                        $"fuse={RuleLog.Shown(fuse)}");
            }

            return;
        }

        ZDO zdo = _nview.GetZDO();
        zdo.Set(LitKey, (long)(Now() * 1000d));
        zdo.Set(LighterKey, playerId);
        zdo.Set(FuseKey, fuse > 0.5f ? fuse : DynamiteRules.FuseSeconds);
        GunNoise.Alert(transform.position, NoiseRules.FuseRadius, Player.GetPlayer(playerId),
            "dynamite fuse lit"); // D-149: a little, like a pickaxe hit
    }

    // D-108 (user: "show timer on screen"): every client shows the countdown of a burning pack to its own player when
    // they are within the blast or a little beyond it (DynamiteRules.ShowsTimer), as the big centre message, ten times
    // a second.
    private void Countdown()
    {
        if (RuleLog.Due("DynamiteCharge.Countdown", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteCharge.Countdown", RuleLog.StatusSeconds,
                $"DynamiteCharge.Countdown - tick {System.Environment.TickCount}");
        }

        DynamiteSetup.ChargeKind kind = Kind;
        if (!kind.ShowsTimer || Time.time < _nextTimer)
        {
            if (RuleLog.Due("DynamiteCharge.Countdown:152", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteCharge.Countdown:152", RuleLog.StatusSeconds,
                    $"DynamiteCharge.Countdown: returns because !kind.ShowsTimer || Time.time < _nextTimer (line " +
                        $"152) - _nextTimer={RuleLog.Shown(_nextTimer)}");
            }

            return;
        }

        double lit = LitAt;
        Player me = Player.m_localPlayer;
        if (lit < 0d || me == null || MessageHud.instance == null)
        {
            if (RuleLog.Due("DynamiteCharge.Countdown:155", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteCharge.Countdown:155", RuleLog.StatusSeconds,
                    "DynamiteCharge.Countdown: returns because lit < 0d || me == null || MessageHud.instance == null " +
                        "(line 155)");
            }

            return;
        }

        _nextTimer = Time.time + 0.1f;
        float d = Vector3.Distance(me.transform.position, transform.position);
        if (!DynamiteRules.ShowsTimer(d, kind.Radius()))
        {
            if (RuleLog.Due("DynamiteCharge.Countdown:158", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteCharge.Countdown:158", RuleLog.StatusSeconds,
                    $"DynamiteCharge.Countdown: returns because !DynamiteRules.ShowsTimer(d, kind.Radius()) (line " +
                        $"158) - d={RuleLog.Shown(d)}");
            }

            return;
        }

        LastTimerText = DynamiteRules.TimerText(kind.Name, DynamiteRules.FuseLeft(lit, Now(), Fuse));
        TimerShows++;
        MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, LastTimerText);
    }

    private void Blow()
    {
        _blown = true;
        Vector3 at = transform.position + Vector3.up * 0.15f;
        var lighter = Player.GetPlayer(_nview.GetZDO().GetLong(LighterKey));
        int made = DynamiteSetup.Blast(Kind, at, lighter);
        GunNoise.Alert(at, Kind == DynamiteSetup.PackKind ? NoiseRules.PackBlastRadius : NoiseRules.StickBlastRadius,
            lighter, Kind.Name + " blast"); // D-149: many mobs come
        Blasts++;
        LastBlast = at;
        ModLog.Info("DynamiteCharge: " + Kind.Name + " blast at " + at.ToString("0.0") + " (radius " +
                    Kind.Radius().ToString("0.#") + " m)" + ", " + made + " object(s) made, lit by " +
                    (lighter != null ? lighter.GetPlayerName() : "nobody known"));
        ZNetScene.instance.Destroy(gameObject);
    }

    // sparks at the end of the fuse while it burns (vanilla effects with a network view: only the owner makes them,
    // everyone sees them)
    private void Sparks()
    {
        if (RuleLog.Due("DynamiteCharge.Sparks", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteCharge.Sparks", RuleLog.StatusSeconds,
                $"DynamiteCharge.Sparks - tick {System.Environment.TickCount}");
        }

        if (ZNetScene.instance == null)
        {
            if (RuleLog.Due("DynamiteCharge.Sparks:8", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteCharge.Sparks:8", RuleLog.StatusSeconds,
                    $"DynamiteCharge.Sparks: returns because ZNetScene.instance == null - tick " +
                        $"{System.Environment.TickCount}");
            }

            return;
        }

        Vector3 top = transform.position + Vector3.up * 0.35f;
        _sparks++;
        foreach (string n in SparkEffects)
        {
            GameObject fx = ZNetScene.instance.GetPrefab(n);
            if (fx == null)
            {
                if (RuleLog.Due("DynamiteCharge.Sparks:187", RuleLog.StatusSeconds))
                {
                    ModLog.Every("DynamiteCharge.Sparks:187", RuleLog.StatusSeconds,
                        $"DynamiteCharge.Sparks: skips to the next item (continue) because fx == null (line 187) - " +
                            $"fx={RuleLog.Shown(fx)}");
                }

                continue;
            }

            bool sound = fx.GetComponentInChildren<ZSFX>(true) != null;
            if (sound && _sparks % FuseSoundEvery != 0)
            {
                if (RuleLog.Due("DynamiteCharge.Sparks:189", RuleLog.StatusSeconds))
                {
                    ModLog.Every("DynamiteCharge.Sparks:189", RuleLog.StatusSeconds,
                        "DynamiteCharge.Sparks: skips to the next item (continue) because sound && _sparks % " +
                            "FuseSoundEvery != 0 (line 189)");
                }

                continue;
            }

            Instantiate(fx, top, Quaternion.LookRotation(Vector3.up));
        }
    }

    // a Torch type item equipped in either hand (the hand cannon's rule, CannonInventory.HoldsTorch)
    internal static bool TorchInHand(Humanoid user)
    {
        if (RuleLog.Due("DynamiteCharge.TorchInHand", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteCharge.TorchInHand", RuleLog.StatusSeconds,
                $"DynamiteCharge.TorchInHand(user={RuleLog.Shown(user)})");
        }

        Inventory inv = user != null ? user.GetInventory() : null;
        if (inv == null)
        {
            if (RuleLog.Due("DynamiteCharge.TorchInHand:203", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteCharge.TorchInHand:203", RuleLog.StatusSeconds,
                    $"DynamiteCharge.TorchInHand: returns false because inv == null (line 203) - " +
                        $"user={RuleLog.Shown(user)}, inv={RuleLog.Shown(inv)}");
            }

            return false;
        }

        foreach (ItemDrop.ItemData i in inv.GetAllItems())
        {
            if (i.m_equipped && i.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch)
            {
                if (RuleLog.Due("DynamiteCharge.TorchInHand:205", RuleLog.StatusSeconds))
                {
                    ModLog.Every("DynamiteCharge.TorchInHand:205", RuleLog.StatusSeconds,
                        "DynamiteCharge.TorchInHand: returns true because i.m_equipped && i.m_shared.m_itemType == " +
                            "ItemDrop.ItemData.ItemType.Torch (line 205)");
                }

                return true;
            }
        }

        if (RuleLog.Due("DynamiteCharge.TorchInHand:206", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteCharge.TorchInHand:206", RuleLog.StatusSeconds,
                $"DynamiteCharge.TorchInHand: returns false (line 206) - user={RuleLog.Shown(user)}");
        }

        return false;
    }

    private static double Now()
    {
        double nowResult = ZNet.instance != null ? ZNet.instance.GetTimeSeconds() : Time.time;
        if (RuleLog.Due("DynamiteCharge.Now:9", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteCharge.Now:9", RuleLog.StatusSeconds,
                $"DynamiteCharge.Now: returns {RuleLog.Shown(nowResult)}");
        }

        return nowResult;
    }
}
