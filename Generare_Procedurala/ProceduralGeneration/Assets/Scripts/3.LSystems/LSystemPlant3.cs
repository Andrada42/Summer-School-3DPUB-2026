using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.CodeDom.Compiler;
using System.Text;
using UnityEditor;
using System.Security.Cryptography;
using NaughtyAttributes;

public class LSystemPlant3 : MonoBehaviour
{
    private string generatedString;
    private System.Random rng;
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
        public string replacement = "F[+F][-F][&F][^F]//F[+F][-F][&F][^F]//F";
    }

    [Header("Axiom & Rules")]
    public string axiom = "F";
    public List<Rule> rules = new List<Rule>
    {
        new Rule{symbol = 'F', replacement = "F[+F][-F][&F][^F]//F[+F][-F][&F][^F]//F"}
    };


    [Header("Randomization")]
    [EnableIf("randomize")] public bool generateSeed = true;
    [EnableIf("ShouldEnableSeed")] public int seed = 4247;

    public bool randomize = true;
    [DisableIf("randomize")][Range(0f, 360f)] public float angle = 30f;
    [DisableIf("randomize")][Range(0.1f, 20.0f)] public float segmentLength = 3f;
    [EnableIf("randomize")][MinMaxSlider(10f, 90f)] public Vector2 angleRange = new Vector2(15f, 60f);
    [EnableIf("randomize")][MinMaxSlider(0.1f, 20.0f)] public Vector2 lengthRange = new Vector2(0.2f, 3.5f);
    [EnableIf("randomize")][MinMaxSlider(0.1f, 5.0f)] public Vector2 heigthScaleRange = new Vector2(1f, 1.7f);


    [Header("Settings")]
    [Range(0, 5)] public int iterations = 4;
    public bool autoScale = false;
    [EnableIf("autoScale")][Range(1, 10)] public int scaleFactor = 1;
    [Range(0f, 1f)] public float shrink = 0.15f;            // %
    [Range(0.01f, 1f)] public float width = 0.47f;
    public Material material;


    //  generateSeed    randomize       seed enabled
    //  0               0           =>  X
    //  0               1           =>  V
    //  1               0           =>  X
    //  1               1           =>  X
    private bool ShouldEnableSeed => !generateSeed && randomize;

    void Start()
    {
        if (generateSeed)
            seed = Random.Range(0, 10000);
        rng = new System.Random(seed);
        Generate();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            if (generateSeed)
                seed = Random.Range(0, 10000);
            rng = new System.Random(seed);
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
            length = 1f                     // 100% of segmentLength
        };

        float heigthScale = (float)rng.NextDouble() * (heigthScaleRange.y - heigthScaleRange.x) + heigthScaleRange.x;

        foreach (char c in instructions)
        {
            switch (c)
            {
                case 'F':
                    float actualLength = segmentLength * current.length;
                    if (randomize)
                    {
                        float randomLength = (float)rng.NextDouble() * (lengthRange.y - lengthRange.x) + lengthRange.x;
                        actualLength = randomLength * current.length * heigthScale;
                    }
                    if (autoScale)
                    {
                        float iterationScale = Mathf.Pow(scaleFactor, iterations);
                        actualLength /= iterationScale;
                    }
                    Vector3 newPosition = current.position + current.rotation * Vector3.up * actualLength;
                    CreateLineSegment(current.position, newPosition, id++);
                    current.position = newPosition;
                    break;

                // Left / Right around Oz
                case '+':
                    current.rotation *= Quaternion.Euler(0, 0, GetAngle());
                    break;

                case '-':
                    current.rotation *= Quaternion.Euler(0, 0, -GetAngle());
                    break;

                // Left / Right around Ox
                case '&':
                    current.rotation *= Quaternion.Euler(GetAngle(), 0, 0);
                    break;

                case '^':
                    current.rotation *= Quaternion.Euler(-GetAngle(), 0, 0);
                    break;

                // Left / Right around Oy
                case '\\':
                    current.rotation *= Quaternion.Euler(0, GetAngle(), 0);
                    break;

                case '/':
                    current.rotation *= Quaternion.Euler(0, -GetAngle(), 0);
                    break;

                // Turn around
                case '|':
                    current.rotation *= Quaternion.Euler(0, 0, 180f);
                    break;

                // Stack / Unstack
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

    float GetAngle()
    {
        float actualAngle = angle;
        if (randomize)
            actualAngle = (float)rng.NextDouble() * (angleRange.y - angleRange.x) + angleRange.x;
        return actualAngle;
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
