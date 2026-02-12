using System;
using System.Collections.Generic;
using System.Text;

namespace RuptureProduction
{
    internal class Item
    {
        public Item() { }

        public Item(Dictionary<string, object> o)
        {
            if (o == null)
            {
                throw new Exception("Invalid Items.json Item");
            }
            this.ItemName = o["ItemName"].ToString();
            this.InternalName = o["InternalName"].ToString();
            this.BuildingName = o["BuildingName"].ToString();
            this.AmountProduced = Convert.ToDecimal(o["AmountProduced"]);
            this.Seconds = Convert.ToDecimal(o["Seconds"]);
        }
        public static Dictionary<string, Item> LoadList(object o)
        {
            return LoadList(o as List<object>);
        }

        public static Dictionary<string, Item> LoadList(List<object> l)
        {
            if (l == null)
            {
                throw new Exception("Invalid Items.json Items");
            }
            var items = new Dictionary<string, Item>();

            foreach (var o in l)
            {
                Item item = new Item(o as Dictionary<string, object>);
                items.Add(item.InternalName, item);
            }
            return items;
        }

        public string ItemName {get; set;}
        public string InternalName {get; set;}
        public string BuildingName {get; set;}
        public decimal AmountProduced {get; set;}
        public decimal Seconds {get; set;}

        public string Name
        {
            get
            {
                int i = ItemName.IndexOf('(');
                if (i < 0)
                {
                    return ItemName;
                }
                return ItemName.Substring(0, i).Trim();
            }
        }

        public decimal PerMinute
        {
            get
            {
                if (AmountProduced == 0M || Seconds == 0M)
                {
                    return 0M;
                }
                return AmountProduced * (60M / Seconds);
            }
        }

    }
}
