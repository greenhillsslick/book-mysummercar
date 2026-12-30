using System;
using System.Collections.Generic;
using MSCLoader;
using UnityEngine;

[assembly: System.Reflection.AssemblyVersion("1.2.3.0")]

namespace ModsShop
{
    public enum SpawnMethod { Instantiate, SetActive, Custom }
    public class Checkout
    {
        public GameObject gameObject;
        public string itemID;
        public Vector3 spawnLocation;
    }
    public class ItemDetails
    {
        public string ModID;
        public string ItemID;
    }
    public class Shop
    {
        public List<ItemDetails> items = new List<ItemDetails>();
        public ItemDetails CreateShopItem(Mod mod, string itemID, string itemName, float itemPrice, bool multiplePurchases, Action<Checkout> purchashedAction, GameObject itemObject, SpawnMethod spawnMehod, bool excludeFromShoppingBag) { return new ItemDetails(); }
    }
    public static class ModsShop
    {
        public static Shop GetShopReference() { return null; }
    }
}
