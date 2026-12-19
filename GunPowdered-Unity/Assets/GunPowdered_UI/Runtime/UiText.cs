using System.Collections.Generic;

namespace GunPowdered.Ui
{
    /// <summary>
    /// Player-facing text of the mod, English only (user rule: no other languages). Shared by the game (registered in Plugin.Awake through KydlCore.Common.Loc)
    /// and the Unity preview (English). Every key starts with "gunpowdered_" so it never clashes with another mod.
    /// </summary>
    internal static class UiText
    {
        internal static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "gunpowdered_menu_title", "GunPowdered" },
            { "gunpowdered_menu_footer", "Esc to close" },
            { "gunpowdered_tab_example", "Example" },
            { "gunpowdered_tab_settings", "Settings" },
            { "gunpowdered_tab_example_section", "Example" },
            { "gunpowdered_tab_example_note", "This is the starting tab of the mod in the KY hub (F6). Replace its content in ExampleTabView." },
            { "gunpowdered_tab_example_slider", "Example value" },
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
        };


        /// English text (the Unity preview; the game reads the same table through KydlCore.Common.Loc).
        internal static string English(string key)
        {
            string s;
            return En.TryGetValue(key, out s) ? s : key;
        }
    }
}
