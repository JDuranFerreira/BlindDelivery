# ADR-0001: Transition overlay visibility contract

- Status: Accepted
- Context: covered scene loads in `Blind Delivery`

## Decision

`ISceneTransitionOverlay.IsVisible` means "the cover is currently up". It is `true` after
`FadeOutAsync` and `false` after a completed `FadeInAsync`. `FadeInAsync` is authoritative: once it
returns, the load is uncovered, regardless of what `IsVisible` reports.

`SceneTransitionSequencer` owns the fade choreography and its recovery:

- it checks `IsVisible` only between `FadeOutAsync` and the operation pump, where a hidden cover
  would reveal the new scene before its first frame;
- it does not check `IsVisible` after `FadeInAsync`;
- if anything after a successful `FadeOutAsync` throws — a missing scene, a pumping error, or
  cancellation — it calls `FadeInAsync(CancellationToken.None)` once, swallowing any secondary
  fade error so the original exception reaches the caller.

`TransitionSceneLoader` does not duplicate this recovery.

## Consequences

- A successful load fades in exactly once. Previously, the post-fade-in check saw the production
  overlay's `IsVisible = false`, threw, and the loader's `finally` faded in a second time.
- A failed or cancelled load still takes the opaque, raycast-blocking cover off, so the player is
  not locked behind a black screen.
- Overlay adapters must set `IsVisible = false` at the end of `FadeInAsync`; this is now part of the
  interface contract and is asserted by EditMode tests using a production-like fake.
- The project docs prescribe `docs/adr/` but did not contain it; this is the first entry.
