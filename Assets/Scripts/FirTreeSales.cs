using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class FirTreeSales : MonoBehaviour
{
    [System.Serializable]
    public class Customer
    {
        public string firstName;
        public Animator model;
        public RuntimeAnimatorController motion;
        public Material outfit;
        public float scale = 1;
    }

    [System.Serializable]
    public class Tree
    {
        public Transform trunk;
        public Transform[] branches;
        public int price;
        public string Size => price == 500 ? "маленькую" : price == 750 ? "среднюю" : "большую";
    }

    public Customer[] customers;
    public Tree[] trees;
    public Transform counter;
    public int Revenue { get; private set; }
    public int Sold { get; private set; }
    public bool Waiting { get; private set; }

    readonly List<Tree> stock = new List<Tree>();
    MarketPlayer player;
    SalesDisplay display;
    Tree order;
    string request, receipt, summary;
    bool started;
    float receiptUntil;
    static readonly int Walking = Animator.StringToHash("Walking");

    // Both paths bypass the central benches. Returning customers use the outer lane.
    static readonly Vector3[] Entrance = {
        new Vector3(.65f,.03f,-7.3f), new Vector3(3.6f,.03f,-4f),
        new Vector3(6.9f,.03f,.25f)
    };
    static readonly Vector3[] Exit = {
        new Vector3(7.5f,.03f,2.4f), new Vector3(9.4f,.03f,.8f),
        new Vector3(6.4f,.03f,-4.65f), new Vector3(-.6f,.03f,-6.8f),
        new Vector3(-.6f,-.02f,-9.6f)
    };

    IEnumerator Start()
    {
        player = FindFirstObjectByType<MarketPlayer>();
        if (!player || customers.Length == 0) yield break;
        while (!player.IsPlaying) yield return null;
        display = new SalesDisplay(transform);
        stock.AddRange(trees);
        Shuffle(stock);
        var visitors = new List<Customer>(customers);
        Shuffle(visitors);
        while (stock.Count > 0)
        {
            var visitor = visitors[Sold % visitors.Count];
            var actor = Instantiate(visitor.model, transform);
            actor.name = "Покупатель — " + visitor.firstName;
            actor.transform.SetPositionAndRotation(Entrance[0], Quaternion.identity);
            actor.transform.localScale *= visitor.scale;
            actor.runtimeAnimatorController = visitor.motion;
            actor.applyRootMotion = false;
            actor.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial = visitor.outfit;
            actor.SetBool(Walking, true);
            for (int i = 1; i < Entrance.Length; i++)
                yield return WalkTo(actor.transform, Entrance[i]);

            var front = counter.position - transform.forward * 1.02f;
            front.y = transform.position.y + .03f;
            yield return WalkTo(actor.transform, front);
            actor.transform.rotation = transform.rotation;
            actor.SetBool(Walking, false);
            order = stock[stock.Count - 1];
            request = $"{visitor.firstName}   «Мне {order.Size} ёлку, пожалуйста»\n[E]  Продать за {order.price} ₽";
            Waiting = true;
            while (Waiting) yield return null;
            GiveTree(actor.transform, order);
            StartCoroutine(Leave(actor));
            yield return new WaitForSeconds(2.5f);
        }
    }

    static void Shuffle<T>(List<T> items)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    static IEnumerator WalkTo(Transform actor, Vector3 destination)
    {
        while (Vector3.Distance(actor.position, destination) > .005f)
        {
            var direction = destination - actor.position;
            direction.y = 0;
            if (direction.sqrMagnitude > .0001f)
                actor.rotation = Quaternion.RotateTowards(actor.rotation,
                    Quaternion.LookRotation(direction), 360f * Time.deltaTime);
            actor.position = Vector3.MoveTowards(actor.position, destination, 1.85f * Time.deltaTime);
            yield return null;
        }
        actor.position = destination;
    }

    IEnumerator Leave(Animator actor)
    {
        actor.SetBool(Walking, true);
        foreach (var point in Exit) yield return WalkTo(actor.transform, point);
        Destroy(actor.gameObject);
    }

    static void GiveTree(Transform actor, Tree tree)
    {
        var bundle = new GameObject("Купленная ёлка").transform;
        bundle.position = tree.trunk.position;
        bundle.rotation = actor.rotation;
        tree.trunk.SetParent(bundle, true);
        foreach (var branch in tree.branches) branch.SetParent(bundle, true);
        foreach (var collider in bundle.GetComponentsInChildren<Collider>()) collider.enabled = false;
        bundle.SetParent(actor, true);
        bundle.rotation = actor.rotation * Quaternion.Euler(-18, 0, -12);
        bundle.position = actor.position + actor.right * .48f + Vector3.up * 1.14f;
    }

    bool BehindCounter()
    {
        var point = transform.InverseTransformPoint(player.transform.position);
        var desk = counter.localPosition;
        return Mathf.Abs(point.x - desk.x) < .84f && point.z > desk.z + .42f
            && point.z < desk.z + 1.85f && Mathf.Abs(point.y) < .6f;
    }

    public bool TrySell()
    {
        if (!Waiting || !BehindCounter()) return false;
        Waiting = false;
        stock.RemoveAt(stock.Count - 1);
        Revenue += order.price;
        Sold++;
        receipt = $"Спасибо!   +{order.price} ₽";
        if (stock.Count == 0) summary = $"Все ёлки проданы!   Выручка за смену — {Revenue} ₽";
        receiptUntil = Time.time + 2.4f;
        return true;
    }

    void Update()
    {
        if (display == null) return;
        bool atDesk = BehindCounter();
        started |= atDesk;
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) TrySell();

        string message;
        if (Time.time < receiptUntil) message = receipt;
        else if (stock.Count == 0) message = summary;
        else if (!atDesk) message = started ? "Вернитесь за прилавок с ёлками" :
            "Встаньте за прилавок «Ёлки» справа в конце рынка";
        else if (!Waiting) message = "К вам идёт покупатель…";
        else message = request;
        display.Show(stock.Count, Revenue, message);
    }
}
