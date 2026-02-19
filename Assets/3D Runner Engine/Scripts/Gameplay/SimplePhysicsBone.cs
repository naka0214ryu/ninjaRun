using UnityEngine;
using System.Collections.Generic;

namespace NinjaRun.Physics
{
    public class SimplePhysicsBone : MonoBehaviour
    {
        [System.Serializable]
        public class BoneParticle
        {
            public Transform transform;
            public Vector3 position;
            public Vector3 prevPosition;
            public float lengthToParent;
        }

        [Header("Settings")]
        public Transform rootBone; // Assign the first bone of the scarf
        public Vector3 gravity = new Vector3(0, -0.02f, 0);
        public Vector3 externalForce = Vector3.back * 0.01f; // Slight push back for runner speed effect
        [Range(0, 1)] public float damping = 0.5f; 
        [Range(0, 1)] public float stiffness = 0.05f; 
        public int iterations = 1;

        public bool freezeRotation = true; // If true, only modifies position. For many rigged meshes, this is enough if skin weights are good.

        private List<BoneParticle> particles = new List<BoneParticle>();
        private bool isInitialized = false;
        private Vector3 lastRootPos;

        [Header("Player")]
        public Transform player;

        [Range(0f, 0.01f)]
        public float speedInfluence = 0.002f; // ë¨ìxÇ™óhÇÍÇ…ó^Ç¶ÇÈâeãø

        private Vector3 lastPlayerPos;

        void Start()
        {
            Init();
            if (player != null)
                lastPlayerPos = player.position;
        }

        public void Init()
        {
            if (rootBone == null) rootBone = transform;
            particles.Clear();

            // Recursively add bones
            AddBoneRecursive(rootBone, null);
            isInitialized = true;
            lastRootPos = rootBone.position;
        }

        void AddBoneRecursive(Transform current, BoneParticle parent)
        {
            BoneParticle p = new BoneParticle();
            p.transform = current;
            p.position = current.position;
            p.prevPosition = current.position;

            if (parent != null)
            {
                p.lengthToParent = Vector3.Distance(parent.transform.position, current.position);
            }
            else
            {
                p.lengthToParent = 0;
            }

            particles.Add(p);

            // Simple chain: take first child. 
            // If the scarf splits, this logic needs to be branch-aware, but scarves are usually singular chains or separate roots.
            if (current.childCount > 0)
            {
                // To avoid grabbing non-bone children, we assume the first child is the next bone.
                // In production, might filter by name or component.
                AddBoneRecursive(current.GetChild(0), p);
            }
        }

        public void ResetPhysics()
        {
            if (!isInitialized) return;
            foreach (var p in particles)
            {
                p.position = p.transform.position;
                p.prevPosition = p.transform.position;
            }
            lastRootPos = rootBone.position;
        }

        void LateUpdate()
        {
            // ---- Player Velocity Based Force ----
            if (player != null)
            {
                Vector3 velocity = (player.position - lastPlayerPos) / Time.deltaTime;
                lastPlayerPos = player.position;

                // êiçsï˚å¸ÇÃãtÇ…óÕÇÇ©ÇØÇÈÅiÇ»Ç—Ç´Åj
                externalForce = -velocity * speedInfluence;
            }

            if (!isInitialized || particles.Count == 0) return;
            if (Time.deltaTime <= 0) return;

            // Teleport check
            if (Vector3.Distance(rootBone.position, lastRootPos) > 5.0f)
            {
                ResetPhysics();
                return;
            }
            lastRootPos = rootBone.position;

            // 1. Update positions from animation (if stiffness > 0, we blend)
            // The root is ALWAYS controlled by animation/parent.
            particles[0].position = particles[0].transform.position;
            particles[0].prevPosition = particles[0].transform.position;
            
            // 2. Verlet Integration
            for (int i = 1; i < particles.Count; i++)
            {
                var p = particles[i];
                
                // Save current animation pose as "Goal"
                Vector3 targetPos = p.transform.position;

                Vector3 velocity = (p.position - p.prevPosition) * (1.0f - damping);
                p.prevPosition = p.position;
                p.position += velocity + gravity + externalForce;

                // Stiffness: Pull back to animation pose
                p.position = Vector3.Lerp(p.position, targetPos, stiffness);
            }

            // 3. Constraints (Length)
            for (int iter = 0; iter < iterations; iter++)
            {
                for (int i = 1; i < particles.Count; i++)
                {
                    var p = particles[i];
                    var parent = particles[i-1];

                    Vector3 dir = p.position - parent.position;
                    float currentLen = dir.magnitude;
                    
                    if (currentLen > 0)
                    {
                        // Correction
                        // We want distance to equal lengthToParent
                        // We can move both, or just the child. Since parent is closer to root, moving child is more stable for "hanging" cloth.
                        Vector3 correction = dir.normalized * (currentLen - p.lengthToParent);
                        
                        // Move child closer/further
                        p.position -= correction;
                    }
                }
            }

            // 4. Apply to Transform
            for (int i = 1; i < particles.Count; i++)
            {
                particles[i].transform.position = particles[i].position;
                
                // Optional: LookAt rotation for visual continuity
                if (!freezeRotation)
                {
                    Vector3 dir = particles[i].position - particles[i-1].position;
                    // Rotation logic is complex without twisting. Skipping for "Simple" implementation unless requested.
                }
            }
        }
    }
}
