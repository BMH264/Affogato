using UnityEngine;
using UnityEngine.Windows;

public class BleedingParticleController : DamageParticleController
{
    [SerializeField] Sprite[] bloodDropSprites = new Sprite[4];
    [SerializeField] Sprite[] bloodStatinSprites = new Sprite[5];

    [SerializeField] private float timeToFade = 0.4f; //나중에 const로 교체
    [SerializeField] private float fadingDuration = 0.4f;
    private float time;
    private float currentAlpha => 1f - (time / fadingDuration);
    private bool isFading;

    protected override void OnInstatiated()
    {
        if (bloodDropSprites == null || bloodDropSprites.Length == 0)
            return;

        time = 0f;

        int spriteNumber = Random.Range(0, bloodDropSprites.Length);
        spriteRenderer.sprite = bloodDropSprites[spriteNumber];
    }

    protected override void OnFlightUpdate()
    {
        if (physicalObejct == null)
            return;

        //Apply Gravity
        velocity.y += gravity * Time.deltaTime;

        //Move
        physicalObejct.Move(velocity * Time.deltaTime, input);

        //Reset velocity y if the body hits the ground or ceilings.
        //Reason why this is below Move() is that while staning on a moving platform, the platform also calls Move(), thus they might change above/below value.

        PhysicalObject.CollisionInfo collisionInfo = physicalObejct.collisionInfo;
        if(collisionInfo.below)
        {
            //이거 버그 고쳐야 함
            Vector2 slopeNormal = Vector2.Normalize(physicalObejct.slopeInfo.slopeNormal);
            float angle = Vector2.Angle(Vector2.up, slopeNormal);
            transform.rotation = Quaternion.Euler(new Vector3(0, 0, angle));
            LandOnPlatform();
            return;
        }

        if (collisionInfo.left) {
            transform.rotation = Quaternion.Euler(new Vector3(0, 0, -90f));
            LandOnPlatform();
            return;
        }

        if (collisionInfo.right)
        {
            transform.rotation = Quaternion.Euler(new Vector3(0, 0, +90f));
            LandOnPlatform();
            return;
        }
        if (collisionInfo.above)
        {
            transform.rotation = Quaternion.Euler(new Vector3(0, 0, +180f));
            LandOnPlatform();
            return;
        }

    }
    private void LandOnPlatform()
    {
        isLanded = true;

        if (bloodDropSprites == null || bloodDropSprites.Length == 0)
            return;

        int spriteNumber = Random.Range(0, bloodStatinSprites.Length);
        spriteRenderer.sprite = bloodStatinSprites[spriteNumber];
    }

    protected override void OnLandedUpdate()
    {
        if (timeToFade <= 0 || fadingDuration <= 0)
        {
            Destroy(this.gameObject);
            return;
        }

        time += Time.deltaTime;

        if (!isFading)
        {
            if (timeToFade <= time)
            {
                isFading = true;
                time = 0f;
            }
        }
        else
        {
            if (time <= fadingDuration)
            { 
                Color currentColor = spriteRenderer.color;
                currentColor.a = currentAlpha;
                spriteRenderer.color = currentColor;
            }
            else
            {
                Destroy(this.gameObject);
                return;
            }
        }
    }
}