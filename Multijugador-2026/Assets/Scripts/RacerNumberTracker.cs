using TMPro;
using UnityEngine;

public class RacerNumberTracker : MonoBehaviour
{
	[SerializeField] private CarController car;
	[SerializeField] private TMP_Text text;

	void Update()
	{
		text.text = car.carNumber.ToString();
	}
}