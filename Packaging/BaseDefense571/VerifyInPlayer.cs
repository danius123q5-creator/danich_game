using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using EngineerDefense.BaseMode;
using UnityEngine.UIElements;

public class VerifyInPlayer : MonoBehaviour
{
    const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
    static void ClickRocketArtillery(PlayerController p)
    {
        var t = typeof(PlayerController);
        var categories = (int[][])t.GetField("BuildCategoryItems", Static).GetValue(null);
        int index = Array.IndexOf(categories[6], 57);
        Require(index >= 0, "MLRS missing from Heavy");
        float height = 0, itemTop = 0;
        for (int i = 0; i < categories.Length; i++)
        {
            float rows = Mathf.CeilToInt(categories[i].Length / 3f) * 90;
            if (i < 6) itemTop += 34 + rows;
            height += 38 + rows;
        }
        var draw = t.GetMethod("DrawSideBuildCatalogue", Instance);
        var settings = ScriptableObject.CreateInstance<PanelSettings>();
        var panel = (IPanel)typeof(PanelSettings).GetProperty("panel", Instance).GetValue(settings);
        var container = new IMGUIContainer();
        panel.visualTree.Add(container);
        var bounds = new Rect(0, 0, Screen.width, Screen.height);
        var dispatch = typeof(IMGUIContainer).GetMethod("DoOnGUI", Instance);
        foreach (var phase in new[] {EventType.Layout, EventType.MouseDown, EventType.MouseUp})
        {
            Action catalogue = () =>
            {
                UI.Begin();
                float scrollY = Mathf.Max(0, height - UI.H * .78f);
                t.GetField("buildMenuScroll", Instance).SetValue(p, new Vector2(0, scrollY));
                float cell = (UI.W * .5f - 42) / 3;
                Event.current.type = phase;
                Event.current.button = 0;
                Event.current.mousePosition = new Vector2(UI.W * .46f + index % 3 * (cell + 4) + cell / 2,
                    UI.H * .105f + itemTop + 34 + (index / 3) * 90 + 42 - scrollY);
                draw.Invoke(p, null);
            };
            var evt = new Event { type = phase, button = 0 };
            dispatch.Invoke(container, new object[]{evt, Matrix4x4.identity, bounds, false, bounds, catalogue, true});
            if (phase != EventType.Layout)
                Require(p.SelectedBuild == 57, "MLRS selection at " + phase + " (selected " + p.SelectedBuild + ")");
        }
        container.RemoveFromHierarchy();
        Destroy(settings);
    }
    public static void Begin()
    {
        Application.runInBackground = true;
        var runner = new GameObject("Release verification");
        DontDestroyOnLoad(runner);
        runner.AddComponent<VerifyInPlayer>();
    }
    IEnumerator Start()
    {
        yield return null;
        try
        {
            var host = new GameObject("Test builder");
            host.transform.SetParent(transform);
            host.SetActive(false);
            var p = host.AddComponent<PlayerController>();
            Test(p, 58, 900, 120, 4, typeof(Phalanx), "PhalanxModel");
            Test(p, 59, 640, 200, 6, typeof(FieldGun), "FieldGunModel");
            if (Models.BuildVisual(11, 1).name == "FieldGunModel") throw new Exception("Artillery ID reused");
            var t = typeof(PlayerController);
            var description = t.GetMethod("BDesc", Static);
            foreach (bool english in new[] {true, false})
            {
                Lang.EN = english;
                Require(((string)description.Invoke(null, new object[]{57})).Contains(english ? "MLRS" : "РСЗО"), "description");
                Require((string)description.Invoke(null, new object[]{60}) == "", "missing description");
            }
            ClickRocketArtillery(p);
            var price = PlayerController.BuildPrice(57);
            Test(p, 57, price.x, price.y, 6, typeof(RocketArtillery), "RocketArtilleryModel");
            Debug.Log("BASE571 QA PASS: MLRS selected via catalogue mouse down/up and placed");
            Application.Quit(0);
        }
        catch (Exception e)
        {
            Debug.LogError("BASE571 QA FAIL " + e);
            Application.Quit(3);
        }
    }
    void Test(PlayerController p, int id, int metal, int oil, int category, Type behaviour, string modelName)
    {
        var t = typeof(PlayerController);
        var categories = (int[][])t.GetField("BuildCategoryItems", Static).GetValue(null);
        Require(Array.IndexOf(categories[category], id) >= 0, "menu");
        var price = PlayerController.BuildPrice(id);
        Require(price.x == metal && price.y == oil, "price");
        var place = Array.Find(t.GetMethods(Instance), m => m.Name == "PlaceOne" && m.GetParameters().Length == 5);
        var args = new object[]{id, new Vector3(id * 3, 0, 0), 0f, metal, null};
        p.Metal = metal - 1; p.Oil = oil;
        Require(!(bool)place.Invoke(p,args) && p.Metal == metal-1 && p.Oil == oil, "insufficient metal");
        p.Metal = metal; p.Oil = oil - 1;
        Require(!(bool)place.Invoke(p,args) && p.Metal == metal && p.Oil == oil-1, "insufficient oil");
        p.Oil = oil;
        Require((bool)place.Invoke(p,args) && p.Metal == 0 && p.Oil == 0, "purchase");
        var b = (Buildable)args[4];
        Require(b.GetType() == behaviour && b.BuildCost == metal && b.GetComponent<BoxCollider>(), "spawn");
        var model = Models.BuildVisual(id,1);
        Require(model.name == modelName && model.GetComponentsInChildren<MeshRenderer>().Length >= 8, "model");
        Debug.Log("BASE571 verified " + id + " " + model.name + " " + price);
    }
    static void Require(bool ok, string step) { if (!ok) throw new Exception(step); }
}
