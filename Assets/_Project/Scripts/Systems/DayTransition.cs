using System.Collections;
using TMPro;
using UnityEngine;

namespace DeadRoute
{
    // The HUD belongs to the main scene and stays loaded while HouseInterior is additive.
    public partial class DayManager
    {
        [Header("New day")]
        [Min(.01f)] public float fadeOutSeconds = .7f;
        [Min(.01f)] public float dayTitleSeconds = 1.5f;
        [Min(.01f)] public float fadeInSeconds = .8f;
        public bool HasMetWrench { get; private set; }

        TMP_Text dayTitle;
        Quaternion workRotation;
        AudioClip knocking, opening;

        IEnumerator FadeBlack(float from, float to, float seconds, bool changeDay = false)
        {
            flash.transform.SetAsLastSibling();
            flash.raycastTarget = true;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                flash.color = new Color(0, 0, 0, Mathf.SmoothStep(from, to, t / seconds));
                if (changeDay) AudioManager.Current?.SetFade(1-flash.color.a);
                yield return null;
            }
            flash.color = new Color(0, 0, 0, to);
            if (changeDay) AudioManager.Current?.SetFade(1-to);
            flash.raycastTarget = to > 0;
        }

        IEnumerator ChangeDay()
        {
            hint.text = "";
            yield return FadeBlack(0, 1, fadeOutSeconds,true);
            Day++;
            PrepareMorning();
            status.enabled = false;
            if (!dayTitle)
            {
                dayTitle = Instantiate(status, flash.transform);
                dayTitle.name = "Day Title";
                Place(dayTitle.rectTransform, 0, 0, 1, 1);
                dayTitle.alignment = TextAlignmentOptions.Center;
                dayTitle.enableAutoSizing = false;
                dayTitle.fontSize = 84;
                dayTitle.color = Color.white;
                dayTitle.raycastTarget = false;
            }
            dayTitle.text = $"DAY {Day}\n<size=32><color=#99D8CD>폭격까지 {7-Day}일</color></size>";
            dayTitle.enabled = true;
            AudioManager.Play(Cue.Day);
            yield return new WaitForSecondsRealtime(dayTitleSeconds);
            dayTitle.enabled = false;
            yield return FadeBlack(1, 0, fadeInSeconds,true);
            status.enabled = true;
            Morning();
        }

        IEnumerator Knock()
        {
            State = Phase.Arrival;
            var bank = AudioManager.Current ? AudioManager.Current.Bank : null;
            var sound = bank ? System.Array.Find(bank.sounds, s => s.cue == Cue.Knock) : null;
            var clip = sound?.clips?.Length > 0 ? sound.clips[0] : null;
            if (!clip) knocking = DoorSound(false);
            opening = DoorSound(true);
            AudioManager.Play(Cue.Knock,points[0],fallback:knocking);
            yield return new WaitForSecondsRealtime(clip ? clip.length / sound.pitch : knocking.length);
            Talk("knock", () => StartCoroutine(EnterHouse()));
        }

        IEnumerator EnterHouse()
        {
            State = Phase.Arrival;
            player.ShowMenu(true);
            AudioManager.Play(Cue.Latch,points[0],fallback:opening);
            yield return FadeBlack(0, 1, .25f);

            // Cut to the inside of the existing solid door. Keep the actor clear of the vault.
            Transform actor = wrench.transform;
            Vector3 start = points[0] + Vector3.forward * 1.05f;
            Vector3 finish = points[3];
            start.y = finish.y;
            Vector3 bend = new Vector3(points[0].x + 1.55f, finish.y, finish.z - 2);
            actor.SetPositionAndRotation(start, Quaternion.LookRotation(bend - start));
            wrench.SetActive(true);
            var animator = wrench.GetComponent<Animator>();
            animator.Play("Idle", 0, 0);
            Transform shot = player.view.transform;
            shot.position = new Vector3(points[0].x - 2.8f, 2.85f, points[0].z + 6.5f);
            shot.LookAt(start + Vector3.up);
            yield return FadeBlack(1, 0, .32f);

            animator.CrossFadeInFixedTime("Walk", .12f);
            float stepDistance = 0;
            foreach (Vector3 destination in new[] { bend, finish })
            {
                while ((destination - actor.position).sqrMagnitude > .0001f)
                {
                    Vector3 travel = destination - actor.position;
                    actor.rotation = Quaternion.RotateTowards(actor.rotation, Quaternion.LookRotation(travel),
                        310 * Time.unscaledDeltaTime);
                    var prior = actor.position;
                    actor.position = Vector3.MoveTowards(actor.position, destination, 2.8f * Time.unscaledDeltaTime);
                    stepDistance += Vector3.Distance(prior,actor.position);
                    if (stepDistance >= 1.25f)
                    {
                        AudioManager.Play(Cue.Walk,actor.position);
                        stepDistance = 0;
                    }
                    shot.LookAt(actor.position + Vector3.up);
                    yield return null;
                }
            }
            actor.position = finish;
            animator.CrossFadeInFixedTime("Idle", .15f);
            while (Quaternion.Angle(actor.rotation, workRotation) > .5f)
            {
                actor.rotation = Quaternion.RotateTowards(actor.rotation, workRotation, 330 * Time.unscaledDeltaTime);
                yield return null;
            }
            actor.rotation = workRotation;
            Talk("day2", () =>
            {
                HasMetWrench = true;
                player.Relocate(player.transform.position, 58, true);
                State = Phase.Preparation;
            });
        }

        // Separate dry knocks and a latch followed by a short hinge sound.
        static AudioClip DoorSound(bool openingDoor)
        {
            const int rate = 22050;
            float[] samples = new float[openingDoor ? 15435 : 22050];
            var noise = new System.Random(72);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                float age = openingDoor ? t : t >= .57f ? t - .57f : t >= .23f ? t - .23f : t;
                float tone = openingDoor ? 340 : 145;
                float phase = 2 * Mathf.PI * tone * age;
                float tap = .55f * Mathf.Sin(phase) + .24f * Mathf.Sin(phase * 1.74f);
                float click = ((float)noise.NextDouble() - .5f) * Mathf.Exp(-145 * age);
                samples[i] = tap * Mathf.Exp(-23 * age) + click;
                if (openingDoor && t > .1f)
                    samples[i] += .14f * Mathf.Sin(1900*t - 710*t*t + 2*Mathf.Sin(52*t)) *
                        Mathf.Sin(Mathf.PI * (t-.1f) / .6f);
            }
            var clip = AudioClip.Create(openingDoor ? "Door latch" : "Knock", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
