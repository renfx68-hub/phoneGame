using UnityEngine;

namespace PhoneGame
{
    /// <summary>Simple blocky humanoid with procedural walk / attack animation. Used by player and NPCs.</summary>
    public class CharacterVisual : MonoBehaviour
    {
        Transform lArm, rArm, lLeg, rLeg, torso, weaponSocket;
        GameObject weapon;
        float phase, attackT;
        const float AttackDuration = 0.3f;

        public static CharacterVisual Build(Transform parent, string key, Color shirt, Color pants, Color skin, Color hair)
        {
            var root = new GameObject("Visual").transform;
            root.SetParent(parent, false);
            var v = root.gameObject.AddComponent<CharacterVisual>();
            Color shoe = new Color(0.2f, 0.15f, 0.12f);
            v.torso = Part(root, MeshFactory.Torso(key, shirt, new Color(0.25f, 0.18f, 0.12f)), new Vector3(0, 1.13f, 0));
            Part(v.torso, MeshFactory.Head(key, skin, hair), new Vector3(0, 0.33f, 0));
            v.lArm = Part(root, MeshFactory.Arm(key, shirt, skin), new Vector3(-0.35f, 1.42f, 0));
            v.rArm = Part(root, MeshFactory.Arm(key, shirt, skin), new Vector3(0.35f, 1.42f, 0));
            v.lLeg = Part(root, MeshFactory.Leg(key, pants, shoe), new Vector3(-0.13f, 0.8f, 0));
            v.rLeg = Part(root, MeshFactory.Leg(key, pants, shoe), new Vector3(0.13f, 0.8f, 0));
            v.weaponSocket = new GameObject("WeaponSocket").transform;
            v.weaponSocket.SetParent(v.rArm, false);
            v.weaponSocket.localPosition = new Vector3(0, -0.55f, 0.05f);
            return v;
        }

        static Transform Part(Transform parent, Mesh mesh, Vector3 localPos)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Opaque;
            return go.transform;
        }

        public void SetWeapon(ItemId id)
        {
            if (weapon != null) Destroy(weapon);
            weapon = null;
            if (id == ItemId.None) return;
            weapon = new GameObject("Weapon");
            weapon.transform.SetParent(weaponSocket, false);
            weapon.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Sword(id);
            weapon.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Opaque;
        }

        public void PlayAttack() => attackT = AttackDuration;

        public void Animate(float speed, float dt)
        {
            phase += dt * (2f + speed * 1.8f);
            float amt = Mathf.Clamp01(speed / 4f) * 40f;
            float sw = Mathf.Sin(phase) * amt;
            lLeg.localRotation = Quaternion.Euler(sw, 0, 0);
            rLeg.localRotation = Quaternion.Euler(-sw, 0, 0);
            lArm.localRotation = Quaternion.Euler(-sw * 0.8f, 0, 0);

            if (attackT > 0f)
            {
                attackT -= dt;
                float k = 1f - Mathf.Clamp01(attackT / AttackDuration);
                k = 1f - (1f - k) * (1f - k);
                rArm.localRotation = Quaternion.Euler(Mathf.Lerp(-170f, -15f, k), 0, 0);
            }
            else
            {
                rArm.localRotation = Quaternion.Euler(sw * 0.8f, 0, 0);
            }

            float bob = speed > 0.1f ? Mathf.Abs(Mathf.Sin(phase)) * 0.05f : Mathf.Sin(phase * 0.5f) * 0.01f;
            torso.localPosition = new Vector3(0, 1.13f + bob, 0);
        }
    }
}
