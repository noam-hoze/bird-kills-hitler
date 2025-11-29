// Script for having a typewriter effect for UI
// Prepared by Nick Hwang (https://www.youtube.com/nickhwang)
// Want to get creative? Try a Unicode leading character(https://unicode-table.com/en/blocks/block-elements/)
// Copy Paste from page into Inpector

using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using AK.Wwise;

public class typewriterUI : MonoBehaviour
{
	Text _text;
	TMP_Text _tmpProText;
	string writer;

	[SerializeField] float delayBeforeStart = 0f;
	[SerializeField] float timeBtwChars = 0.1f;
	[SerializeField] string leadingChar = "";
	[SerializeField] bool leadingCharBeforeDelay = false;
	[SerializeField] AK.Wwise.Event typewriterSound; // Wwise event for typewriter sound
	
	public bool startAutomatically = true; // Add this to control automatic start

	// Use this for initialization
	void Start()
	{
		_text = GetComponent<Text>()!;
		_tmpProText = GetComponent<TMP_Text>()!;

		if (startAutomatically)
		{
			StartTypewriter();
		}
		else
		{
			// Just store the text without clearing it
			if (_text != null)
			{
				writer = _text.text;
			}
			if (_tmpProText != null)
			{
				writer = _tmpProText.text;
			}
		}
	}

	public void StartTypewriter()
	{
		if (_text != null)
		{
			// Only store and clear the text when we're actually starting the effect
			writer = _text.text;
			_text.text = "";
			StartCoroutine("TypeWriterText");
		}

		if (_tmpProText != null)
		{
			// Only store and clear the text when we're actually starting the effect
			writer = _tmpProText.text;
			_tmpProText.text = "";
			StartCoroutine("TypeWriterTMP");
		}
	}

	IEnumerator TypeWriterText()
	{
		_text.text = leadingCharBeforeDelay ? leadingChar : "";

		yield return new WaitForSeconds(delayBeforeStart);

		foreach (char c in writer)
		{
			if (_text.text.Length > 0)
			{
				_text.text = _text.text.Substring(0, _text.text.Length - leadingChar.Length);
			}
			_text.text += c;
			_text.text += leadingChar;
			
			// Only play sound for non-space characters
			if (typewriterSound != null && !char.IsWhiteSpace(c))
			{
				typewriterSound.Post(gameObject);
			}
			
			yield return new WaitForSeconds(timeBtwChars);
		}

		if(leadingChar != "")
        {
			_text.text = _text.text.Substring(0, _text.text.Length - leadingChar.Length);
		}
	}

	IEnumerator TypeWriterTMP()
    {
        _tmpProText.text = leadingCharBeforeDelay ? leadingChar : "";

        yield return new WaitForSeconds(delayBeforeStart);

		foreach (char c in writer)
		{
			if (_tmpProText.text.Length > 0)
			{
				_tmpProText.text = _tmpProText.text.Substring(0, _tmpProText.text.Length - leadingChar.Length);
			}
			_tmpProText.text += c;
			_tmpProText.text += leadingChar;
			
			// Only play sound for non-space characters
			if (typewriterSound != null && !char.IsWhiteSpace(c))
			{
				typewriterSound.Post(gameObject);
			}
			
			yield return new WaitForSeconds(timeBtwChars);
		}

		if (leadingChar != "")
		{
			_tmpProText.text = _tmpProText.text.Substring(0, _tmpProText.text.Length - leadingChar.Length);
		}
	}
}
