using UnityEngine;

// The exit door: a sci-fi gate that slides open when you walk up to it,
// and closes again if you walk away.
//
// The door model and its opening motion come from Sketchfab (see
// Models/ExitDoor/README.txt). We redesigned it to match the level:
// dark metal, glowing yellow pipes, circuit-board neon and our logo.
//
// The opening and closing are animation clips (.anim files) played by an
// Animator Controller in Resources/Animations:
//   ExitDoor_Open.anim   - the artist's door animation + our light turning on
//   ExitDoor_Close.anim  - the same, backwards
//   ExitDoor.controller  - states "Closed" and "Open", switched by the
//                          bool parameter "Open"
// You can open the clips in Unity's Animation window and the controller
// in the Animator window.
public class ExitDoor : MonoBehaviour
{
    private const float OpenDistance = 7f;    // starts opening when you are this close
    private const float CloseDistance = 10f;  // closes when you walk this far away
    private const float Size = 10.2f / 9f;    // the model is 9 m wide; the doorway is 10 m

    private Animator animator;
    private Transform player;
    private BoxCollider blocker;   // fills the opening while the door is shut
    private bool open;

    public static void Build(Transform world, Transform player, Material wall, Material yellow, Material cyan)
    {
        GameObject model = Resources.Load<GameObject>("Doors/ExitDoor");
        RuntimeAnimatorController controller =
            Resources.Load<RuntimeAnimatorController>("Animations/ExitDoor");
        if (model == null || controller == null)
            return;   // no door if the files are missing

        // On the floor of the exit platform, in front of the finish.
        GameObject root = new GameObject("ExitDoor");
        root.transform.SetParent(world, false);
        root.transform.position = new Vector3(0f, 3f, 61f);

        // The door model. The clips move its parts by name ("Model/...").
        GameObject door = Instantiate(model, root.transform);
        door.name = "Model";
        door.transform.localScale = Vector3.one * Size;

        SkinnedMeshRenderer mesh = door.GetComponentInChildren<SkinnedMeshRenderer>();
        mesh.updateWhenOffscreen = true;
        // The neon parts breathe softly (Unity animation clip on the glow).
        AnimationFactory.Glow(mesh.gameObject, 0.75f, 1.15f, 2.4f);

        // Glowing circuit traces and our logo (see DoorCircuit.cs and DoorLogo.cs).
        // They ride on the two sliding halves, which these two bones move.
        Transform left = door.transform.Find("Armature/Bone/Bone.018/Bone.017");
        Transform right = door.transform.Find("Armature/Bone/Bone.015/Bone.014");
        DoorCircuit.Build(root.transform, left, right, yellow, cyan);

        // Wall pieces on both sides, so the door sits in a wall.
        Box(root.transform, "Wall_Left", new Vector3(-7.55f, 1.65f, 0f), new Vector3(4.9f, 3.3f, 1.5f), wall);
        Box(root.transform, "Wall_Right", new Vector3(7.55f, 1.65f, 0f), new Vector3(4.9f, 3.3f, 1.5f), wall);

        // The model has no collision, so add invisible solid blocks: one for
        // the machinery on each side, and one in the opening while it's shut.
        Solid(root.transform, "Solid_Left", new Vector3(-3.975f, 1.65f, 0f), new Vector3(2.25f, 3.3f, 1.5f));
        Solid(root.transform, "Solid_Right", new Vector3(3.975f, 1.65f, 0f), new Vector3(2.25f, 3.3f, 1.5f));
        BoxCollider blocker = Solid(root.transform, "Blocker", new Vector3(0f, 1.65f, 0f), new Vector3(5.7f, 3.3f, 0.4f));

        // Soft yellow light behind the door: off while closed, the clips fade
        // it in so the goal glows through the opening.
        GameObject lightObject = new GameObject("DoorLight");
        lightObject.transform.SetParent(root.transform, false);
        lightObject.transform.localPosition = new Vector3(0f, 1.6f, 1.8f);
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.7f, 0.15f);
        light.range = 6f;
        light.intensity = 0f;
        light.renderMode = LightRenderMode.ForcePixel;

        ExitDoor exit = root.AddComponent<ExitDoor>();
        exit.player = player;
        exit.blocker = blocker;
        exit.animator = root.AddComponent<Animator>();
        exit.animator.runtimeAnimatorController = controller;
        exit.animator.Play("Closed", 0, 1f);   // start at the end of "Close": shut
    }

    private static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        PanelTexture.Fit(box);
    }

    // An invisible box you can't walk through.
    private static BoxCollider Solid(Transform parent, string name, Vector3 position, Vector3 size)
    {
        GameObject solid = new GameObject(name);
        solid.transform.SetParent(parent, false);
        solid.transform.localPosition = position;
        BoxCollider box = solid.AddComponent<BoxCollider>();
        box.size = size;
        return box;
    }

    private void Update()
    {
        if (player == null)
            return;

        Vector3 offset = player.position - transform.position;
        offset.y = 0f;
        float distance = offset.magnitude;

        // Two distances, so it doesn't flicker open/shut at the edge.
        if (!open && distance < OpenDistance)
            open = true;
        else if (open && distance > CloseDistance)
            open = false;

        animator.SetBool("Open", open);
        blocker.enabled = !open;
    }
}
