using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.CodeDom.Compiler;
using System.Text;
using UnityEditor;

public class LSystemPlant : MonoBehaviour
{
    private int seed = 0;
    private string generatedString;
    private struct TurtleState
    {
        public Vector3 position;
        public Quaternion rotation;
        public float length;             // cat de mare e un segment
    }

    [System.Serializable]
    public class Rule
    {
        public char symbol = 'F';
        public string replacement = "F[+F]F[-F]F";
    }

    [Header("Axiom & Rules")]
    public string axiom = "F";
    public List<Rule> rules = new List<Rule>
    {
        new Rule{symbol = 'F', replacement = "F[+F]F[-F]F"}
    };

    [Header("Settings")]
    [Range(0, 6)] public int iterations = 5;
    [Range(0f, 360f)] public float angle = 25.7f;
    [Range(0f, 10f)] public float segmentLength = 1f;
    [Range(0f, 1f)] public float shrink = 0.15f;            // %
    [Range(0.1f, 1f)] public float width = 0.47f;
    public Material material;

    void Start()
    {
        seed = Random.Range(0, 10000);
        Generate();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            seed = Random.Range(0, 10000);
            Generate();
        }
    }

    void Generate()
    {
        ClearPreviousLines();
        generatedString = BuildString();
        DrawTurtle(generatedString);
    }

    void ClearPreviousLines()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);     // sterge fix cand se apeleaza functia, ci nu la final de frame
        
    }

    string BuildString()
    {
        string current = axiom;
        for (int i = 0; i < iterations; i++)
        {
            StringBuilder next = new StringBuilder();
            foreach (char c in current)
            {
                string replacement = GetReplacement(c);
                next.Append(replacement);

            }
            current = next.ToString();
        }
        return current;
    }

    string GetReplacement(char c)
    {
        foreach (Rule rule in rules)
            if (rule.symbol == c)
                return rule.replacement;
            
        return c.ToString();
    }
    void DrawTurtle(string instructions)
    {
        int id = 0;
        Stack<TurtleState> stateStack = new Stack<TurtleState>();
        TurtleState current = new TurtleState
        {
            position = transform.position,
            rotation = Quaternion.identity,
            length = segmentLength
        };

        foreach (char c in instructions)
        {
            switch (c)
            {
                case 'F':
                    Vector3 newPosition = current.position + current.rotation * Vector3.up * current.length;
                    CreateLineSegment(current.position, newPosition, id++);
                    current.position = newPosition;
                    break;

                case '+':
                    current.rotation *= Quaternion.Euler(0, 0, angle);
                    break;

                case '-':
                    current.rotation *= Quaternion.Euler(0, 0, -angle);
                    break;

                case '[':
                    stateStack.Push(current);
                    current.length *= (1 - shrink);
                    break;

                case ']':
                    if (stateStack.Count > 0)
                    {
                        current = stateStack.Pop();
                    }
                    break;
            }
        }
    }

    void CreateLineSegment(Vector3 init, Vector3 final, int id)
    {
        GameObject segment = new GameObject($"segment_{id}");
        segment.transform.parent = this.transform;

        LineRenderer lr = segment.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.SetPosition(0, init);
        lr.SetPosition(1, final);
        lr.startWidth = width;
        lr.endWidth = width;
        lr.material = material;
    }
}
