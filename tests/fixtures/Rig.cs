using System;
using System.Collections.Generic;
using System.Linq;

class Obj
{
    public int GetInstanceID() => 1;

    public T GetComponentInParent<T>()
        where T : new() => new T();

    public static implicit operator bool(Obj a) => a != null;

    public string name = "Zombie_top";
    public bool activeInHierarchy = true;
}

class Transform : Obj
{
    public Transform parent;
    public int position,
        localRotation;
    public Obj gameObject = new();
    public Dictionary<string, Transform> tree = new();

    public Transform Find(string key) => tree.GetValueOrDefault(key);
}

class Player : Obj
{
    public Obj gameObject = new();
    public bool IsYourPlayer = false;
    public Player Profile => this;
    public Player Info => this;
    public Player Settings => this;
    public int Role => 1;
    public bool UseSimpleAnimator => true;
    public Player PlayerBones => this;
    public Transform[] Upperarms;
    public Transform LeftPalm,
        RightPalm;
    public Transform transform = new();
    public bool IsObservedPlayer;
    public Transform[] roots;

    public Transform[] GetComponentsInChildren<T>(bool v) => roots;
}

class Skeleton : Obj
{
    public Player owner = new();
    public Dictionary<string, Transform> Bones = new();

    public Player GetComponentInParent<T>() => owner;
}

class Skin
{
    public string[] _bonePaths;
    public string _rootBonePath = "Root_Joint";
    public Skeleton _skeleton = new();
    public SkinnedMeshRenderer _skinnedMeshRenderer = new();
}

class SkinnedMeshRenderer : Obj
{
    public Transform rootBone;
    public Transform[] bones;
    public Obj sharedMesh = new();
}

class RigTest
{
    class PendingBody
    {
        public Skin skin;
        public SkinnedMeshRenderer mesh;
    }

    static bool IsInfected(int role) => role == 1;

    static int logged,
        seen,
        failures,
        skinAudits;

    static void ProbeError(Exception ex) => throw ex;

    static void Schedule(Skin skin, SkinnedMeshRenderer mesh) { }

    static class Debug
    {
        public static void LogWarning(string s) => Console.WriteLine(s);

        public static void Log(string s) => Console.WriteLine(s);
    }

    // INSERT_PRODUCTION_METHODS
    static void Main()
    {
        const string chest = "Base HumanPelvis/Base HumanSpine2/Base HumanSpine3/";
        string[] names =
        {
            chest + "Base HumanLCollarbone",
            chest + "Base HumanRCollarbone",
            chest + "Base HumanLCollarbone/Base HumanLUpperarm",
        };
        Transform Root()
        {
            var t = new Transform { name = "Root_Joint" };
            foreach (var n in names)
                t.tree.Add(n, new Transform());
            return t;
        }
        var a = Root();
        var b = Root();
        var s = new Skin { _bonePaths = names.Select(n => "Root_Joint/" + n).ToArray() };
        var m = s._skinnedMeshRenderer;
        m.bones = b.tree.Values.ToArray();
        m.rootBone = b;
        s._skeleton.owner.roots = new[] { a, b };
        if (Exact(s, m, out _) || s._skeleton.Bones.Count > 0)
            throw new Exception("ambiguous");
        b.tree.Remove(names[2]);
        if (!Exact(s, m, out var root) || root != a)
            throw new Exception("unique hierarchy");
        const string path = "Root_Joint/Base HumanPelvis/Base HumanSpine2/Base HumanSpine3";
        var head = new Skin { _bonePaths = new[] { path }, _rootBonePath = null };
        head._skinnedMeshRenderer.name = "Zombie_wildman_head_2_lod0";
        var spine = new Transform { name = "Base HumanSpine3" };
        head._skeleton.Bones["long"] = spine;
        head._skeleton.owner.roots = new Transform[0];
        Check(head, out _);
        if (head._skeleton.Bones[path] != spine)
            throw new Exception("missing spine");
        var native = new Transform();
        head._skeleton.Bones[path] = native;
        Check(head, out _);
        if (head._skeleton.Bones[path] != native)
            throw new Exception("native overwritten");
        Console.WriteLine("Zombie head missing spine alias and native preservation passed");
    }
}
