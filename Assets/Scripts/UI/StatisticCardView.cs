using UnityEngine;
using UnityEngine.UI;

public sealed class StatisticCardView : MonoBehaviour
{
    private Text labelText;
    private Text valueText;

    public void Initialize(Text label, Text value)
    {
        labelText = label;
        valueText = value;
    }

    public void SetValue(string value)
    {
        if (valueText != null)
            valueText.text = value;
    }
}
