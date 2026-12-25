using System;
using System.Reflection;
using SyncShoal;
using UnityEngine;

static class PoseChecks
{
    static int passed;

    static void Test(bool ok, string name)
    {
        if (!ok)
        {
            throw new Exception(name);
        }
        passed++;
    }

    static MemberInfo Member(string name)
    {
        return typeof(SyncPose).GetMember(name, BindingFlags.Instance | BindingFlags.NonPublic)[0];
    }

    static void Message(SyncPose pose, string name)
    {
        ((MethodInfo)Member(name)).Invoke(pose, null);
    }

    static void SetEnabled(SyncPose pose, bool value)
    {
        pose.enabled = value;
        Message(pose, value ? "OnEnable" : "OnDisable");
    }

    static SyncPose Create(out Transform visual)
    {
        var pose = new SyncPose();
        visual = new Transform { parent = pose.transform };
        ((FieldInfo)Member("visual")).SetValue(pose, visual);
        Message(pose, "Awake");
        Message(pose, "OnEnable");
        return pose;
    }

    static Pose At(float x)
    {
        return new Pose(new Vector3(x), new Quaternion());
    }

    static void Main()
    {
        Transform visual;
        var fish = Create(out visual);
        Test(!visual.gameObject.activeSelf, "hidden before the first update");
        Test(fish.Receive(0, 1, At(5)) && visual.gameObject.activeSelf && visual.position.x == 5, "spawn");

        SetEnabled(fish, false);
        Test(!visual.gameObject.activeSelf, "hidden while disabled");
        SetEnabled(fish, true);
        Test(!fish.Receive(0, 1, At(5)) && visual.gameObject.activeSelf && visual.position.x == 5,
             "a still object returns without a new update");

        SetEnabled(fish, false);
        Test(fish.Receive(0, 2, At(8)) && !visual.gameObject.activeSelf, "update while disabled stays hidden");
        SetEnabled(fish, true);
        Test(visual.gameObject.activeSelf && visual.position.x == 8, "return at the latest pose");

        SetEnabled(fish, false);
        Test(fish.Despawn(0, 3), "removal while disabled");
        SetEnabled(fish, true);
        Test(!visual.gameObject.activeSelf && !fish.Receive(0, 4, At(9)), "removed object stays hidden");
        Test(fish.Receive(1, 0, At(2)) && visual.gameObject.activeSelf, "reused ID");

        var broken = new SyncPose();
        Message(broken, "Awake");
        Test(Debug.errors == 1 && !broken.enabled && !broken.Receive(0, 1, At(1)), "missing visual");
        Console.WriteLine(passed + " SyncPose checks passed");
    }
}
