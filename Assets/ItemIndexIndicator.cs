using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ItemIndexIndicator : MonoBehaviour
{
    public int currentIndex;

    public Image[] indexIndicatorSprites;
    
    public Color selectedColor;

    public Color normalColor;

    public float selectedSizeIncrease;

    // Start is called before the first frame update
    void Start()
    {
        indexIndicatorSprites = transform.GetComponentsInChildren<Image>();
        UpdateSprites(0);
    }

    public void UpdateSprites(int newIndex)
    {
        currentIndex = newIndex;
        int index = 0;
        foreach(Image sprite in indexIndicatorSprites)
        {
            if (currentIndex == index)
            {
                sprite.color = selectedColor;
                sprite.gameObject.transform.localScale = new Vector3(1 * selectedSizeIncrease, 1* selectedSizeIncrease, 1* selectedSizeIncrease);
            }
            else
            {
                sprite.color = normalColor;
                sprite.gameObject.transform.localScale = new Vector3(1, 1, 1);
            }
            index++;
        }
    }

}
