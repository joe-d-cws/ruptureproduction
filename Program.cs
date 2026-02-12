using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace RuptureProduction
{
    internal class Program
    {
        private static Dictionary<string, Building> buildings;
        private static Dictionary<string, Item> items;

        private static void LoadItemJson()
        {
            var json = JsonParser.ParseValue(File.ReadAllText("Items.json"));

            Dictionary<string, object> itemRoot = json as Dictionary<string, object>;
            if (itemRoot == null)
            {
                throw new Exception("Invalid Items.json root");
            }

            buildings = Building.LoadList(itemRoot["Buildings"]);

            items = Item.LoadList(itemRoot["Items"]);

            return;
        }

        private static Dictionary<string, object> GetJsonItems(Dictionary<string, object> parent, string path)
        {
            var names = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

            Dictionary<string, object> result = parent;

            foreach (string name in names)
            {
                result = result[name] as Dictionary<string, object>;
                if (result == null)
                {
                    throw new Exception($"Invalid {path} at {name}");
                }
            }

            return result;
        }

        private static List<object> GetJsonArray(Dictionary<string, object> parent, string name)
        {
            return parent[name] as List<object>;
        }

        private static string GetSelectedRecipe(string fragment)
        {
            /*
/Script/Chimera.CrCraftingFragment(SelectedRecipe="/Script/Chimera.CrItemRecipeData'/Game/Chimera/Crafting/CR_Lens.CR_Lens'",CurrentRecipe="/Script/Chimera.CrItemRecipeData'/Game/Chimera/Crafting/CR_Lens.CR_Lens'",ItemBasedData=(Item=None,CorporationIndex=0,Level=0),CraftingSpeed=1.000000,ReservedItems=((ItemId=(Handle=AF0AFB1744F402E549E5C197694F5E67),ItemDataBase="/Game/Chimera/Items/I_Glass.I_Glass_C'/Game/Chimera/Items/I_Glass.Default__I_Glass_C'",Count=10),(ItemId=(Handle=2EBDAF5B4A8AB5D7228B38AB2370F753),ItemDataBase="/Game/Chimera/Items/I_HardeningAgent.I_HardeningAgent_C'/Game/Chimera/Items/I_HardeningAgent.Default__I_HardeningAgent_C'",Count=8),(ItemId=(Handle=976BB6A641998E1DBD8C7F8DF7772950),ItemDataBase="/Game/Chimera/Items/I_SyntheticResin.I_SyntheticResin_C'/Game/Chimera/Items/I_SyntheticResin.Default__I_SyntheticResin_C'",Count=8)),bIsMissingItems=False,MissingItems=,bOutputFull=False,LastStartTime=344929.875000,LastHaltTime=0.000000,CraftingProgress=0.622258,CraftingStartAnimWorldTime=120548.203125,CraftingAnimProgressSeconds=224389.140625,CraftingMultiplier=1)            
            */

            int i = fragment.IndexOf("SelectedRecipe=");
            if (i < 0)
            {
                return null;
            }
            string sub = fragment.Substring(i + 15);
            if (!sub.StartsWith('"'))
            {
                return null;
            }
            int j = sub.IndexOf('"', 1);
            if (j < 0)
            {
                return null;
            }
            sub = sub.Substring(1, j - 1);
            if (sub.StartsWith("/Script/Chimera.CrItemRecipeData'"))
            {
                sub = sub.Substring(33, sub.Length - 34);
            }
            return sub;
        }

        private static void AddProduction(string internalName, Dictionary<string, decimal> production)
        {
            if (!items.ContainsKey(internalName))
            {
                return;
            }
            var item = items[internalName];

            string realName = item.Name;

            if (!production.ContainsKey(realName))
            {
                production.Add(realName, 0M);
            }

            production[realName] += item.PerMinute;
        }

        private static void Analyze(string fileName)
        {
            SaveFileService sfs = new SaveFileService();

            var file = sfs.LoadSaveFile(fileName);

            var json = JsonParser.ParseValue(file.JsonContent);

            Dictionary<string, object> root = json as Dictionary<string, object>;
            if (root == null)
            {
                throw new Exception("Invalid save file root");
            }

            var customNames = GetJsonItems(root, "itemData/CrBuildingCustomNameSubsystem/customNames");

            var entities = GetJsonItems(root, "itemData/Mass/entities");

            Dictionary<string, int> counts = new Dictionary<string, int>();

            foreach (var building in buildings.Values)
            {
                counts.Add(building.Name, 0);
            }

            var production = new Dictionary<string, decimal>();

            foreach (var kvp in entities)
            {
                string entityName = kvp.Key;
                Dictionary<string, object> entity = kvp.Value as Dictionary<string, object>;
                if (entity == null)
                {
                    Console.Error.WriteLine("Invalid entity " + entityName);
                    continue;
                }

                var spawnData = GetJsonItems(entity, "spawnData");

                string entityConfigDataPath = spawnData["entityConfigDataPath"].ToString();

                if (buildings.ContainsKey(entityConfigDataPath))
                {
                    var building = buildings[entityConfigDataPath];
                    counts[building.Name]++;

                    var fragmentValues = GetJsonArray(entity, "fragmentValues");

                    foreach (var fragmentValue in fragmentValues)
                    {
                        string f = fragmentValue.ToString();
                        if (f.StartsWith("/Script/Chimera.CrCraftingFragment"))
                        {
                            string recipe = GetSelectedRecipe(f);
                            if (!string.IsNullOrEmpty(recipe))
                            {
                                AddProduction(recipe, production);
                            }
                        }
                    }
                }
            }

            Console.WriteLine("Building counts:");
            foreach (var kvp in counts.OrderBy(x => x.Key))
            {
                if (kvp.Value > 0)
                {
                    Console.WriteLine($"  {kvp.Key}: {kvp.Value}");
                }
            }

            Console.WriteLine("\r\nProduction:");
            foreach (var kvp in production.OrderBy(x => x.Key))
            {
                if (kvp.Value > 0)
                {
                    Console.WriteLine($"  {kvp.Key}: {kvp.Value} / minute");
                }
            }
        }

        static void Main(string[] args)
        {
            if (args.Length == 0)
            {
                Console.WriteLine("File name not specified.");
                Console.WriteLine("Save games are in C:\\Program Files (x86)\\Steam\\userdata\\[Number]\\1631270\\remote\\Saved\\SaveGames.");
                return;
            }

            string fileName = args[0];

            if (!File.Exists(fileName))
            {
                Console.WriteLine($"File not found: {fileName}");
                return;
            }

            LoadItemJson();

            Analyze(fileName);
        }
    }
}
