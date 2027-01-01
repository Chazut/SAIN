using System.Collections.Generic;
using EFT;
using SAIN.Models.Enums;
using SAIN.Models.Structs;
using UnityEngine;

namespace SAIN.SAINComponent.Classes.EnemyClasses;

public class EnemyPartDataClass
{
    private readonly RaycastResult[] _raycastResults =
    [
        new RaycastResult(), // LineofSight
        new RaycastResult(), // Shoot
        new RaycastResult(), // Vision
    ];

    public float TimeSeen { get; private set; }

    public bool CanBeSeen { get; private set; }
    public bool LineOfSight { get; private set; }
    public bool CanShoot { get; private set; }

    public Vector3? ShootPoint
    {
        get { return CanShoot ? _raycastResults[(int)ERaycastCheck.Shoot].GetSuccessPoint() : null; }
    }

    private readonly Dictionary<EBodyPartColliderType, BodyPartCollider> _colliderDictionary = [];

    public EnemyPartDataClass(EBodyPart bodyPart, BifacialTransform transform, List<BodyPartCollider> colliders)
    {
        BodyPart = bodyPart;
        Transform = transform;
        Colliders = colliders;
        _indexMax = colliders.Count - 1;

        foreach (BodyPartCollider collider in colliders)
        {
            var colliderType = collider.BodyPartColliderType;
            if (!_colliderDictionary.ContainsKey(colliderType))
            {
                _colliderDictionary.Add(colliderType, collider);
            }
        }
    }

    internal EnemyPartsClass Owner { private get; set; }

    public void Update(float currentTime)
    {
        Owner?.Invalidate();
        Refresh(currentTime);
    }

    internal void Refresh(float currentTime)
    {
        const float SUCCESS_PERIOD = 0.25f;
        float lineOfSightSuccessTime = _raycastResults[(int)ERaycastCheck.LineofSight].TimeLastSuccess;
        LineOfSight = currentTime - lineOfSightSuccessTime <= SUCCESS_PERIOD;
        float shootSuccessTime = _raycastResults[(int)ERaycastCheck.Shoot].TimeLastSuccess;
        CanShoot = currentTime - shootSuccessTime <= SUCCESS_PERIOD;
        if (!LineOfSight)
        {
            CanBeSeen = false;
            TimeSeen = -1f;
            return;
        }

        float visionSuccessTime = _raycastResults[(int)ERaycastCheck.Vision].TimeLastSuccess;
        CanBeSeen = currentTime - visionSuccessTime <= SUCCESS_PERIOD;
        if (!CanBeSeen)
        {
            TimeSeen = -1f;
            return;
        }

        if (TimeSeen <= 0f)
        {
            TimeSeen = Time.time;
        }
    }

    public void SetLineOfSight(Vector3 castPoint, EBodyPartColliderType colliderType, RaycastHit raycastHit, ERaycastCheck type, float time)
    {
        Owner?.Invalidate();
        _raycastResults[(int)type].Update(castPoint, _colliderDictionary[colliderType], raycastHit, time);
    }

    // IDs are only valid for this synchronous analysis pass. A collision
    // replaces the entry and never treats a different collider as a hit.
    internal sealed class BatchColliders
    {
        private readonly int[] _ids = new int[256];
        private readonly bool[] _clear = new bool[256];

#if SPT5
        private readonly Dictionary<BodyPartCollider, Transform> _transforms = new(ReferenceEqualityComparer.Instance);

        // Only share the component lookup. Each observer keeps its own cast
        // point and conversion, using the live pose when reading this batch.
        internal Vector3 LocalPoint(BodyPartCollider body, Vector3 point)
        {
            if (!_transforms.TryGetValue(body, out var transform))
            {
                transform = body.transform;
                _transforms.Add(body, transform);
            }

            return transform.InverseTransformPoint(point);
        }
#endif

        internal void Clear()
        {
            System.Array.Clear(_ids, 0, _ids.Length);
#if SPT5
            _transforms.Clear();
#endif
        }

        internal bool IsClear(int id, in RaycastHit hit)
        {
            if (id == 0)
            {
                return true;
            }

            int slot = (id ^ (id >> 8)) & 255;
            if (_ids[slot] != id)
            {
                _clear[slot] = hit.collider == null;
                _ids[slot] = id;
            }

            return _clear[slot];
        }
    }

    internal void ApplyRaycastHits(
        Vector3 castPoint,
        EBodyPartColliderType colliderType,
        RaycastHit sight,
        RaycastHit vision,
        RaycastHit shot,
        float time,
        BatchColliders batch = null
    )
    {
        Owner?.Invalidate();
        // All three rays end at the same point on the same body part in this batch.
        var collider = _colliderDictionary[colliderType];
        Vector3? localPoint = null;
        // Resolve each distinct nonzero ID once per triplet, sharing results across parts when available.
        int a = sight.colliderInstanceID;
        int b = vision.colliderInstanceID;
        int c = shot.colliderInstanceID;
        bool sightClear = (batch?.IsClear(a, sight) ?? (a == 0 || sight.collider == null));
        bool visionClear = b == a ? sightClear : (batch?.IsClear(b, vision) ?? (b == 0 || vision.collider == null));
        bool shotClear =
            c == a ? sightClear
            : c == b ? visionClear
            : (batch?.IsClear(c, shot) ?? (c == 0 || shot.collider == null));
#if SPT5
        if (batch != null && (sightClear || visionClear || shotClear))
        {
            localPoint = batch.LocalPoint(collider, castPoint);
        }
#endif
        _raycastResults[(int)ERaycastCheck.LineofSight].Update(castPoint, collider, sight, time, ref localPoint, sightClear);
        _raycastResults[(int)ERaycastCheck.Vision].Update(castPoint, collider, vision, time, ref localPoint, visionClear);
        _raycastResults[(int)ERaycastCheck.Shoot].Update(castPoint, collider, shot, time, ref localPoint, shotClear);
        // The visibility grace period can outlast the last unobstructed ray by several frames.
        if (BodyPart == EBodyPart.Chest && sightClear && visionClear && shotClear)
        {
            Owner?.RememberClearChest(castPoint, time);
        }
    }

    public SAINBodyPartRaycast GetRaycast()
    {
        return GetRaycast(null);
    }

    internal SAINBodyPartRaycast GetRaycast(Dictionary<BodyPartCollider, ColliderSample> samples)
    {
        BodyPartCollider collider = GetCollider();
        if (samples == null || !samples.TryGetValue(collider, out var sample))
        {
            sample = new ColliderSample(collider);
            samples?.Add(collider, sample);
        }

        return new SAINBodyPartRaycast
        {
            CastPoint = sample.ClosestPoint(),
            PartType = BodyPart,
            ColliderType = sample.ColliderType,
        };
    }

    public readonly EBodyPart BodyPart;
    public readonly List<BodyPartCollider> Colliders;
    public readonly BifacialTransform Transform;

    private BodyPartCollider GetCollider()
    {
        BodyPartCollider collider = Colliders[_index];
        _index++;
        if (_index > _indexMax)
        {
            _index = 0;
        }

        return collider;
    }

    private int _index;
    private readonly int _indexMax;

    internal readonly struct ColliderSample
    {
        internal readonly EBodyPartColliderType ColliderType;
        private readonly Collider collider;
        private readonly Vector3 _position;
        private readonly float size;

        internal ColliderSample(BodyPartCollider bodyPart)
        {
            ColliderType = bodyPart.BodyPartColliderType;
            collider = bodyPart.Collider;
            _position = bodyPart.transform.position;
            var bounds = collider == null ? default : collider.bounds.size;
            size = bounds.x;
            if (bounds.y < size)
            {
                size = bounds.y;
            }

            if (bounds.z < size)
            {
                size = bounds.z;
            }
        }

        internal Vector3 ClosestPoint()
        {
#if SPT5
            // Keep one independent Unity draw and one physics query per observer.
            var point = UnityEngine.Random.insideUnitSphere;
            point.x = _position.x + point.x * size;
            point.y = _position.y + point.y * size;
            point.z = _position.z + point.z * size;
            return collider.ClosestPoint(point);
#else
            return collider.ClosestPoint(_position + UnityEngine.Random.insideUnitSphere * size);
#endif
        }
    }
}
