using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace RuptureProduction
{
    internal class Building
    {
        public Building() { }

        public Building(Dictionary<string, object> o)
        {
            if (o == null)
            {
                throw new FormatException("Invalid Items.json Building");
            }
            this.Name = o["Name"].ToString();
            this.InternalName = o["InternalName"].ToString();
        }

        public static Dictionary<string, Building> LoadList(object o)
        {
            return LoadList(o as List<object>);
        }

        public static Dictionary<string, Building> LoadList(List<object> l)
        {
            if (l == null)
            {
                throw new Exception("Invalid Items.json Buildings");
            }
            var buildings = new Dictionary<string, Building>();

            foreach (var o in l)
            {
                Building building = new Building(o as Dictionary<string, object>);
                buildings.Add(building.InternalName, building);
            }
            return buildings;
        }

        public string Name { get; set; }

        public string InternalName { get; set; }
    }
}
