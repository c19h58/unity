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
        public float pace = 1;
    }

    [System.Serializable]
    public class Tree
    {
        public Transform trunk;
        public Transform[] branches;
        public int price;
        public string Size => price == 500 ? "маленькую" : price == 750 ? "среднюю" : "большую";

        public void SetVisible(bool visible)
        {
            trunk.gameObject.SetActive(visible);
            foreach (var branch in branches) branch.gameObject.SetActive(visible);
        }
    }

    public Customer[] customers;
    public Tree[] trees;
    public Transform counter;
    public int Revenue { get; private set; }
    public int Cash { get; private set; }
    public int Sold { get; private set; }
    public bool Waiting { get; private set; }

    const int Cost = 350;
    const float DeliverySeconds = 10f;
    readonly List<Tree> stock = new List<Tree>();
    readonly Queue<Tree> emptyStands = new Queue<Tree>();
    int inTransit;
    float deadline;
    Transform buyer;
    MarketPlayer player;
    SalesDisplay display;
    Tree order;
    string request, receipt;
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
        foreach (var visitor in VisitorQueue())
        {
            while (stock.Count == 0) yield return null;
            var actor = Instantiate(visitor.model, transform);
            actor.name = "Покупатель — " + visitor.firstName;
            actor.transform.SetPositionAndRotation(Entrance[0], Quaternion.identity);
            actor.transform.localScale *= visitor.scale;
            actor.runtimeAnimatorController = visitor.motion;
            actor.speed = Mathf.Clamp(visitor.pace, .85f, 1.15f);
            actor.applyRootMotion = false;
            actor.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial = visitor.outfit;
            actor.SetBool(Walking, true);
            for (int i = 1; i < Entrance.Length; i++)
                yield return WalkTo(actor, Entrance[i]);

            var front = counter.position - transform.forward * 1.02f;
            front.y = transform.position.y + .03f;
            yield return WalkTo(actor, front);
            actor.transform.rotation = transform.rotation;
            actor.SetBool(Walking, false);
            buyer = actor.transform;
            order = stock[Random.Range(0, stock.Count)];
            deadline = Time.time + Random.Range(20f, 45f);
            string line = string.Format(Greetings[Random.Range(0, Greetings.Length)], order.Size);
            request = $"{visitor.firstName}   «{line}»\n[E]  Продать за {order.price} ₽";
            Waiting = true;
            while (Waiting) yield return null;
            buyer = null;
            order = null;
            StartCoroutine(Leave(actor));
            yield return new WaitForSeconds(2.5f);
        }
    }

    static readonly string[] Greetings = {
        "Мне {0} ёлку, пожалуйста",
        "А можно {0}? Дома уже игрушки достали!",
        "Давайте {0}, беру!",
        "Покажите {0} ёлочку",
        "Мне бы {0}, в подарок",
        "Заверните {0}, пожалуйста"
    };

    // Outfits of the same model share an animation controller. Keep them apart
    // even when a new round starts, including visits that ended without a sale.
    IEnumerable<Customer> VisitorQueue()
    {
        var round = new List<Customer>(customers);
        var previous = new List<Customer>();
        while (true)
        {
            // Keep the last valid order if a proposed swap breaks the spacing.
            // Check the wraparound too, so repeating the round is always safe.
            for (int attempt = 0; attempt < round.Count * 10; attempt++)
            {
                int i = Random.Range(0, round.Count);
                int j = Random.Range(0, round.Count);
                (round[i], round[j]) = (round[j], round[i]);
                if (!Spaced(round, previous))
                    (round[i], round[j]) = (round[j], round[i]);
            }
            foreach (var visitor in round) yield return visitor;
            previous.Clear();
            previous.AddRange(round);
        }
    }

    static bool Spaced(List<Customer> round, List<Customer> previous)
    {
        int count = round.Count;
        for (int i = 0; i < count; i++)
        {
            for (int back = 1; back <= Mathf.Min(6, count - 1); back++)
            {
                int j = (i + count - back) % count;
                if (back <= 2 && round[i].motion == round[j].motion) return false;
                if (back > i && previous.Count > 0 &&
                    (round[i] == previous[j] || (back <= 2 && round[i].motion == previous[j].motion)))
                    return false;
            }
        }
        return true;
    }

    static IEnumerator WalkTo(Animator animator, Vector3 destination)
    {
        var actor = animator.transform;
        while (Vector3.Distance(actor.position, destination) > .005f)
        {
            var direction = destination - actor.position;
            direction.y = 0;
            if (direction.sqrMagnitude > .0001f)
                actor.rotation = Quaternion.RotateTowards(actor.rotation,
                    Quaternion.LookRotation(direction), 360f * Time.deltaTime);
            actor.position = Vector3.MoveTowards(actor.position, destination, 1.85f * animator.speed * Time.deltaTime);
            yield return null;
        }
        actor.position = destination;
    }

    IEnumerator Leave(Animator actor)
    {
        actor.SetBool(Walking, true);
        foreach (var point in Exit) yield return WalkTo(actor, point);
        Destroy(actor.gameObject);
    }

    static void GiveTree(Transform actor, Tree tree)
    {
        var bundle = new GameObject("Купленная ёлка").transform;
        bundle.position = tree.trunk.position;
        bundle.rotation = actor.rotation;
        // The originals stay on their stands so a delivery can restore them.
        Instantiate(tree.trunk, bundle, true);
        foreach (var branch in tree.branches) Instantiate(branch, bundle, true);
        tree.SetVisible(false);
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
        if (!Waiting || Time.time >= deadline || !BehindCounter()) return false;
        Waiting = false;
        GiveTree(buyer, order);
        stock.Remove(order);
        emptyStands.Enqueue(order);
        Revenue += order.price;
        Cash += order.price;
        Sold++;
        receipt = $"Спасибо!   +{order.price} ₽";
        receiptUntil = Time.time + 2.4f;
        return true;
    }

    public bool TryBuy()
    {
        if (display == null || !BehindCounter() || emptyStands.Count == 0 || Cash < Cost)
            return false;
        Cash -= Cost;
        inTransit++;
        StartCoroutine(Deliver(emptyStands.Dequeue()));
        return true;
    }

    IEnumerator Deliver(Tree tree)
    {
        yield return new WaitForSeconds(DeliverySeconds);
        tree.SetVisible(true);
        stock.Add(tree);
        inTransit--;
    }

    void Update()
    {
        if (display == null) return;
        bool atDesk = BehindCounter();
        started |= atDesk;
        if (Waiting && Time.time >= deadline)
        {
            Waiting = false;
            receipt = "Покупатель не дождался и ушёл";
            receiptUntil = Time.time + 2.4f;
        }
        var keys = Keyboard.current;
        if (keys != null && keys.eKey.wasPressedThisFrame) TrySell();
        if (keys != null && keys.bKey.wasPressedThisFrame) TryBuy();

        string message;
        if (Time.time < receiptUntil) message = receipt;
        else if (!atDesk) message = started ? "Вернитесь за прилавок с ёлками" :
            "Встаньте за прилавок «Ёлки» справа в конце рынка";
        else if (stock.Count == 0) message = inTransit > 0 ? "Ждём поставку ёлок…" :
            "Ёлки закончились. Закажите новую партию";
        else if (!Waiting) message = "К вам идёт покупатель…";
        else message = request;
        display.Show(stock.Count, Cash, message, atDesk && emptyStands.Count > 0, inTransit, Cost);
    }
}
