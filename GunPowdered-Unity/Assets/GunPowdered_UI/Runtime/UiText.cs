// UiText.cs - Player-facing text of the mod, English only (user rule: no other languages). Shared by ...

using System.Collections.Generic;

namespace GunPowdered.Ui;

/// <summary>
///     Player-facing text of the mod, English only (user rule: no other languages). Shared by the game (registered in
///     Plugin.Awake through KydlCore.Common.Loc) and the Unity preview (English). Every key starts with "gunpowdered_"
///     so it never clashes with another mod.
/// </summary>
internal static class UiText
{
    internal static readonly Dictionary<string, string> En = new()
    {
        { "gunpowdered_menu_title", "GunPowdered" },
        { "gunpowdered_menu_footer", "Esc to close" },
        { "gunpowdered_tab_settings", "Settings" },
        { "gunpowdered_run_grinding", "Grinding" },
        { "gunpowdered_run_leaching", "Leaching" },
        { "gunpowdered_msg_grinding", "The gunpowder is being ground" },
        { "gunpowdered_msg_leaching", "The saltpeter is forming" },
        { "gunpowdered_use_take_water", "Take all water" },
        { "gunpowdered_msg_aim_hint", "Aim with the camera - attack with a torch in hand lights the fuse" },
        { "gunpowdered_msg_loading_stopped", "Loading stopped" },
        { "gunpowdered_msg_cannon_loaded", "Mobile Cannon loaded" },
        { "gunpowdered_msg_too_tired", "Too tired to move the cannon" },
        { "gunpowdered_name_mobile_cannon", "Mobile Cannon" },
        { "gunpowdered_msg_unhitched", "Unhitched the Mobile Cannon" },
        { "gunpowdered_msg_hitched", "Hitched the Mobile Cannon to {0}" },
        { "gunpowdered_msg_water_off", "Water is switched off" },
        { "gunpowdered_msg_face_water", "Face open water to fill the bucket" },
        { "gunpowdered_msg_inventory_full", "Your inventory is full" },
        { "gunpowdered_msg_took_water", "Took {0} Water" },
        { "gunpowdered_msg_asksvin_only", "Only an Asksvin can wear the harness" },
        { "gunpowdered_msg_hitched_asksvin", "The cannon is hitched to an Asksvin: unhitch it at the tow ring" },
        { "gunpowdered_msg_need_pickaxe", "You need a pickaxe" },
        { "gunpowdered_msg_batch_added", "Added {0} {1}, {2} {3} and {4} {5}" },
        { "gunpowdered_msg_collected", "Collected {0} {1}" },
        { "gunpowdered_msg_need_cannon", "You need a Hand Cannon to mount" },
        { "gunpowdered_msg_cannon_mounted_already", "A Hand Cannon is already mounted" },
        { "gunpowdered_msg_mount_first", "Mount a Hand Cannon first" },
        { "gunpowdered_msg_hand_loaded_already", "The Hand Cannon is already loaded" },
        { "gunpowdered_msg_hand_load_first", "Load the Hand Cannon first" },
        { "gunpowdered_msg_need_iron_ball", "You need an Iron Cannon Ball or a better one" },
        { "gunpowdered_msg_need_torch", "Hold a torch to light the fuse" },
        { "gunpowdered_msg_fuse_already", "The fuse is already burning" },
        { "gunpowdered_msg_need_powder", "You need {0} Gunpowder" },
        { "gunpowdered_msg_need_torch_dynamite", "Hold a Torch to light the fuse" },
        { "gunpowdered_msg_fuse_burning", "The fuse is burning - get away!" },
        { "gunpowdered_msg_fuse_burning_left", "The fuse is burning - get away! ({0} s)" },
        { "gunpowdered_msg_no_ground", "No place for the dynamite here" },
        { "gunpowdered_msg_timer", "{0}: {1} s - get away!" },
        { "gunpowdered_msg_lead", "Lead (walk back or forward with it)" },
        { "gunpowdered_msg_lead_let_go", "Let go of the chest rope" },
        { "gunpowdered_msg_tame_first", "Tame the Asksvin first" },
        { "gunpowdered_msg_saddle_first", "Put a saddle on the Asksvin first" },
        { "gunpowdered_msg_has_harness", "This Asksvin already wears a harness" },
        { "gunpowdered_msg_let_go_cannon", "Let go of the cannon first" },
        { "gunpowdered_msg_already_hitched", "The cannon is already hitched" },
        { "gunpowdered_msg_no_asksvin_near", "No harnessed Asksvin within {0} m of the tow ring" },
        { "gunpowdered_msg_mobile_loaded_already", "The Mobile Cannon is already loaded" },
        {
            "gunpowdered_msg_mobile_load_first",
            "Load the Mobile Cannon first (gunpowder and a Flametal Cannon Ball at the muzzle)"
        },
        { "gunpowdered_msg_need_flametal_ball", "You need a Flametal Cannon Ball or a better one" },
        { "gunpowdered_msg_musket_full", "The Iron Musket is fully loaded" },
        { "gunpowdered_msg_need_cartridges", "You need Cartridges" },
        { "gunpowdered_msg_musket_empty", "The Iron Musket is empty: reload it" },
        { "gunpowdered_msg_raise_first", "Raise the Iron Musket first" },
        { "gunpowdered_msg_raise_first_key", "Raise the Iron Musket first ({0})" },
        { "gunpowdered_msg_reload_swimming", "You cannot reload while swimming" },
        { "gunpowdered_msg_reload_jumping", "You cannot reload while jumping" },
        { "gunpowdered_msg_wait_loading", "Wait for the loading to finish" },
        { "gunpowdered_msg_already_loading", "Already loading" },
        { "gunpowdered_msg_mounted", "{0} mounted" },
        { "gunpowdered_msg_taken_off", "{0} taken off" },
        { "gunpowdered_msg_loaded", "{0} loaded" },
        { "gunpowdered_msg_wears_harness", "{0} wears the cannon harness" },
        { "gunpowdered_msg_starts", "{0} starts" },
        { "gunpowdered_use_light_dynamite", "Light the fuse (hold a Torch)" },
        { "gunpowdered_use_light_cannon", "Light the fuse (torch in hand)" },
        { "gunpowdered_use_take_off", "Take the cannon off" },
        { "gunpowdered_use_mount", "Mount {0}" },
        { "gunpowdered_use_load_hand", "Load ({0} Gunpowder + 1 {1} or better)" },
        { "gunpowdered_use_load_mobile", "Load gunpowder and a Flametal Cannon Ball" },
        { "gunpowdered_use_aim", "Aim" },
        { "gunpowdered_use_stop_aiming", "Stop aiming" },
        { "gunpowdered_use_barrel", "Raise / lower the barrel" },
        { "gunpowdered_use_hitch", "Hitch to a harnessed Asksvin" },
        { "gunpowdered_use_unhitch", "Unhitch from the Asksvin" },
        { "gunpowdered_use_fill", "Fill" },
        { "gunpowdered_use_collect", "Collect {0} {1}" },
        { "gunpowdered_name_chest_rope", "Chest rope" },
        { "gunpowdered_name_muzzle", "Mobile Cannon muzzle" },
        { "gunpowdered_name_touch_hole", "Mobile Cannon touch hole" },
        { "gunpowdered_name_crank", "Elevation crank" },
        { "gunpowdered_name_crank_at", "Elevation crank: {0} deg" },
        { "gunpowdered_name_tow_ring", "Mobile Cannon tow ring" },
        { "gunpowdered_name_cannon_loading", "{0} (loading ...)" },
        { "gunpowdered_name_cannon_fuse", "{0} (the fuse burns!)" },
        { "gunpowdered_name_cannon_empty", "{0} (empty)" },
        { "gunpowdered_name_cannon_loading_now", "{0} (loading...)" },
        { "gunpowdered_name_cannon_fuse_burning", "{0} (fuse burning!)" },
        { "gunpowdered_name_cannon_loaded", "{0} (loaded)" },
        { "gunpowdered_name_mouse_wheel", "Mouse wheel" },
        { "gunpowdered_name_holds", "Holds {0}" },
        { "gunpowdered_name_wearing_harness", "Wears a cannon harness" },
        { "gunpowdered_name_upgrades", "Upgrades {0}/{1}: up to {2} -> {3}, {4} min" },
        { "gunpowdered_name_time_left", "{0} ({1} min left)" },
        { "gunpowdered_name_cannot_start", "Cannot start yet: {0}" },
        { "gunpowdered_name_starting", "Starting" },
        { "gunpowdered_msg_needs_three", "Needs {0} more {1}, {2} more {3} and {4} more {5}" },
        { "gunpowdered_msg_needs_two", "Needs {0} more {1} and {2} more {3}" },
        { "gunpowdered_msg_needs_one", "Needs {0} more {1}" },
        { "gunpowdered_hint_fire", "Fire" },
        { "gunpowdered_hint_reload", "Reload" },
        { "gunpowdered_hint_block", "Block" },
        { "gunpowdered_hint_aim", "Both hands" }
    };


    /// English text (the Unity preview; the game reads the same table through KydlCore.Common.Loc).
    internal static string English(string key)
    {
        string s;
        return En.TryGetValue(key, out s) ? s : key;
    }
}
