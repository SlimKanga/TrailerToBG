using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Input;
using System.IO;

namespace TrailerToBG
{
    public class TrailerToBG : GenericPlugin
    {
        private static readonly ILogger logger = LogManager.GetLogger();

        private TrailerToBGSettingsViewModel settings { get; set; }

        public override Guid Id { get; } = Guid.Parse("876d2f62-e255-4012-9bbc-59fd490781fb");

        public TrailerToBG(IPlayniteAPI api) : base(api)
        {
            settings = new TrailerToBGSettingsViewModel(this);
            Properties = new GenericPluginProperties
            {
                HasSettings = true
            };
        }

        public override ISettings GetSettings(bool firstRunSettings)
        {
            return settings;
        }

        public override UserControl GetSettingsView(bool firstRunSettings)
        {
            return new TrailerToBGSettingsView();
        }
        public override void OnGameSelected(OnGameSelectedEventArgs args)
        {
            
        }


        // To add new main menu items override GetMainMenuItems
        public override IEnumerable<MainMenuItem> GetMainMenuItems(GetMainMenuItemsArgs args)
        {
            return null;
        }


        // To add new game menu items override GetGameMenuItems
        public override IEnumerable<GameMenuItem> GetGameMenuItems(GetGameMenuItemsArgs args)
        {
            yield return new GameMenuItem
            {
                Description = "Import selected games microvideo(s)",
                MenuSection = "Trailer Importer",
                Action = a => ImportMp4(args.Games),

            };
            yield return new GameMenuItem
            {

                Description = "Delete selected games microvideo(s)",
                MenuSection = "Trailer Importer",
                Action = (a) =>
                {
                    PlayniteApi.Dialogs.ShowMessage("Currently Unimplemented");
                }
            };
        }
        //take the micro trailer from the ExtraMetadata folder and put it in the BackgroundChanger folder, then add it to the json file. If any step fails, skip the game and log it.
        //An import will always fail if the game hasn't been clicked at least ONCE after Background Changer has been installed,
        //because the json file is made/overwritten on the first click, which is tracked internally.
        private void ImportMp4(IEnumerable<Game> games)
        {
            string playnitepath = PlayniteApi.Paths.ApplicationPath;
            string bgchHome = Path.Combine(playnitepath, "ExtensionsData", "3afdd02b-db6c-4b60-8faa-2971d6dfad2a");
            var log = new List<string>();
            int imp = 0;
            int skip = 0;

            foreach (var game in games)
            {
                string gId = game.Id.ToString();
                string emdl = Path.Combine(playnitepath, "ExtraMetadata", "games", gId, "VideoMicrotrailer.mp4");
                string bgch = Path.Combine(bgchHome, "Images", gId);
                string jsonPath = Path.Combine(bgchHome, "BackgroundChanger", $"{gId}.json");

                if (!Directory.Exists(bgch))
                {
                    Directory.CreateDirectory(bgch);
                }

                if (!File.Exists(jsonPath))
                {
                    //this doesnt work, will get overwritten by Background Changer
                    //File.WriteAllText(jsonPath, $@"{{""Items""[],""DateLastRefresh"":""{DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.fffffff")}Z"",""GameExist"":true,""Id:{gId}"",""Name"":""{game.Name}""}}");
                    log.Add($"{game.Name} has no JSON.");
                    skip++;
                }
                else
                {
                    string json = File.ReadAllText(jsonPath);
                    int insertIndex = json.LastIndexOf(']');

                    if (json.Contains(".mp4"))
                    {
                        log.Add($"{game.Name} already has micro trailer.");
                        skip++;
                    }
                    else
                    {
                        if (insertIndex == -1)
                        {
                            log.Add($"{game.Name} has invalid json file.");
                            skip++;
                        }
                        else
                        {
                            if (!File.Exists(emdl))
                            {
                                log.Add($"{game.Name} has no micro trailer.");
                                skip++;
                            }
                            else
                            {
                                
                                var sb = new System.Text.StringBuilder();

                                sb.Append(json.Substring(0, insertIndex));

                                if (json.LastIndexOf('[') != insertIndex - 1)
                                    sb.Append(",");

                                sb.Append($@"{{""Name"":""VideoMicrotrailer.mp4"",""FolderName"":""{gId}"",""IsDefault"":false,""IsCover"":false,""IsFavorite"":true}}");
                                sb.Append(json.Substring(insertIndex));

                                File.WriteAllText(jsonPath, sb.ToString());

                                string destPath = Path.Combine(bgch, "VideoMicroTrailer.mp4");
                                File.Copy(emdl, destPath, true);
                                imp++;
                                log.Add($"{game.Name} has succesfully been imported.");
                                PlayniteApi.Database.Games.Update(game);
                            }
                        }
                    }
                }
            }
            string logreview = $"Imported {imp} games. Skipped {skip} games.";
            string timestamp = DateTime.Now.ToString("yy-MM-dd_HH-mm-ss");
            string exdat = Path.Combine(GetPluginUserDataPath(), timestamp + ".log");
            log.Insert(0, logreview);
            File.WriteAllText(exdat, string.Join(Environment.NewLine, log));
            PlayniteApi.Dialogs.ShowMessage($"{logreview} Check log for more details. Restart Playnite if you see no change.");

        }
    }
}