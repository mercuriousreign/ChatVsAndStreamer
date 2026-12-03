using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Content.Interaction;

public class StreamerBotMovement : MonoBehaviour
{
    // Adjust speed in the Unity Inspector
	public float moveSpeed = 5.0f; 
	public Rigidbody rb;
    public Slider accelerator;
    public Slider torque;
    public Toggle power;

    public XRKnob boatwheel;
    public XRJoystick joystick;
    //public XRPushButton onbutton;
    public XRLever onlever;
    BoatVoteEffect voteEffect;
    BoatControllerKB keyboardBoat;

    // The keyboard boat is the one in play on the non-VR scene; chat commands drive it as well as the VR controls.
    BoatControllerKB ResolveKeyboardBoat()
    {
        if (keyboardBoat == null)
            keyboardBoat = FindAnyObjectByType<BoatControllerKB>();
        return keyboardBoat != null && keyboardBoat.isActiveAndEnabled ? keyboardBoat : null;
    }

    BoatVoteEffect ResolveVoteEffect()
    {
        if (voteEffect != null)
            return voteEffect;

        BoatControllerKB kb = ResolveKeyboardBoat();
        if (kb != null)
        {
            voteEffect = kb.GetComponent<BoatVoteEffect>();
            if (voteEffect == null)
                voteEffect = kb.gameObject.AddComponent<BoatVoteEffect>();
            return voteEffect;
        }

        BoatController boat = null;
        if (rb != null)
        {
            BoatController onHull = rb.GetComponent<BoatController>();
            if (onHull != null && onHull.isActiveAndEnabled)
                boat = onHull;
        }

        if (boat == null)
            boat = FindAnyObjectByType<BoatController>();

        if (boat == null)
        {
            Debug.LogWarning("[StreamerBotMovement] No BoatController for vote effects.");
            return null;
        }

        voteEffect = boat.GetComponent<BoatVoteEffect>();
        if (voteEffect == null)
            voteEffect = boat.gameObject.AddComponent<BoatVoteEffect>();
        return voteEffect;
    }

    // This method handles your incoming UDP string.
    // The text is cleaned first (quotes, spaces, upper case) so "!Power ON" and "\"!power on\"" both work.
    public void ParseUDPMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        string clean = message.Trim().Trim('"', '\'').Trim().ToLowerInvariant();
        string[] fragment = clean.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
        if (fragment.Length == 0)
            return;

        string command = fragment[0].TrimStart('!');
        string argument = fragment.Length > 1 ? fragment[1] : "";

        switch (command)
        {
            case "accel":
                if (TryParseNumber(argument, out float accel))
                {
                    Debug.Log("[StreamerBotMovement] chat accel " + accel);

                    // Keyboard boat first, so a missing VR control below can never block chat.
                    BoatControllerKB kb = ResolveKeyboardBoat();
                    if (kb != null)
                        kb.SetChatAccel(accel);

                    if (accelerator != null)
                        accelerator.value = accel;
                    if (joystick != null)
                        joystick.value = new Vector2(0, accel);
                }
                else
                {
                    Debug.LogWarning("[StreamerBotMovement] !accel needs a number from -1 to 1. Got: \"" + message + "\"");
                }
                break;

            case "turn":
                if (TryParseNumber(argument, out float turn))
                {
                    Debug.Log("[StreamerBotMovement] chat turn " + turn);
                    BoatControllerKB kb = ResolveKeyboardBoat();
                    if (kb != null)
                        kb.SetChatTurn(turn);

                    if (torque != null)
                        torque.value = turn;
                    if (boatwheel != null)
                        boatwheel.value = turn;
                }
                else
                {
                    Debug.LogWarning("[StreamerBotMovement] !turn needs a number from 0 to 1. Got: \"" + message + "\"");
                }
                break;

            case "power":
                if (argument != "on" && argument != "off")
                {
                    Debug.LogWarning("[StreamerBotMovement] !power needs on or off. Got: \"" + message + "\"");
                    break;
                }

                bool on = argument == "on";
                if (on)
                {
                    BoatVoteEffect active = ResolveVoteEffect();
                    if (active != null && active.BlocksPowerOn)
                    {
                        Debug.Log("[StreamerBotMovement] !power on ignored: the engine is cut by a vote.");
                        break;
                    }
                }

                BoatControllerKB kbBoat = ResolveKeyboardBoat();
                if (kbBoat != null)
                    kbBoat.SetChatPower(on);
                else
                    Debug.LogWarning("[StreamerBotMovement] !power " + argument + ": no active BoatControllerKB found.");

                if (onlever != null)
                    onlever.value = on;
                break;

            case "vote":
                string effectName = fragment.Length > 1 ? string.Join("", fragment, 1, fragment.Length - 1) : "";
                if (effectName == "kill")
                {
                    this.gameObject.SetActive(false);
                    return;
                }

                BoatVoteEffect effect = ResolveVoteEffect();
                if (effect != null)
                    effect.Apply(effectName);
                break;
        }
    }

    static bool TryParseNumber(string text, out float value)
    {
        // Accept "0.5" and "0,5" whatever the computer's language setting is.
        return float.TryParse(text.Replace(',', '.'), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out value);
    }

    private void ExecuteMovement(string direction)
    {
        switch (direction)
        {
            case "left":
                transform.Translate(Vector3.left * moveSpeed);
                break;
            case "right":
                transform.Translate(Vector3.right * moveSpeed);
                break;
            case "up":
                transform.Translate(Vector3.forward * moveSpeed); // Use Vector3.up for 2D games
                break;
            case "down":
                transform.Translate(Vector3.back * moveSpeed);    // Use Vector3.down for 2D games
                break;
            default:
                // Ignores exclamation commands that aren't directions (like !hello)
                break;
        }
    }
}
