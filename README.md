# aon helper

my code mod for celeste/everest. updated whenever i feel like it

current features:

### Entities

- Resizable Heart
  - its a crystal heart you can resize the hitbox of
- Feather Dash Switch
  - dash switch except you bounce into it with a feather to activate it
- Feather Bounce Scam Controller
  - lets you change how low the feather timer needs to be in order for feather bouncing to kill your momentum
- Modify Rebound Controller
  - modifies the rebound you get from breaking dash blocks/hitting kevins to set/conserve speed (allows for independent control of the x and y directions as well as top/bottom vs left/right rebounds)
- Fling Bird No Skip Controller
  - makes vanilla flingbirds not run to the next position when you're too far past their current position
- Foreground Styleground Bloom Controller
  - allows you to apply bloom to foreground stylegrounds (either all of them or only ones with a certain tag)
- Unforgiving Spikes
  - spikes that don't check player speed (or check player velocity instead) before killing you
- Clamp Light Color Controller
  - allows you to set the "maximum" light color, i.e. no light is allowed to have a color brighter than this. useful for when you want overlapping light sources to not blend into white or when you want to make white stuff a different color. allows both "clamp" and "tint" options
- Darker Matter
  - a (mostly faithful) port of the ahorn-only dark matter entity
- Lightning Wallbounce Controller
  - gives lightning solid hitboxes like fire and ice barriers while the player is dashing (or always)
- Seamless Lightning Controller
  - makes lightning visually connect to the edges of rooms
- Intro Facing Controller
  - makes the map intro animation face whatever way u want
- Colorgrade Tweaks Controller
  - lets you modify/fix some bugs with the vanilla colorgrading system, such as colorgrades interpolating between the closest colors and the colorgrading for the green channel being a little off what it should be
- Dream Dash Through Transition Controller
  - lets u use dream blocks across screen transitions properly. note: while this controller is active, dream dashing into the side of a screen where there is no available transition will kill you
- Dream Lock Block
  - an inactive dream block that can be unlocked to become active
- Glass Lock Block
  - a lock block version of glass blocks from vanilla
- Glass Lock Block Controller
  - a controller for the colors and visuals of glass lock blocks
- Foreground Tile Light Occlusion Controller
  - fixes lights with nonstandard radii clipping through foreground tiles and allows some fg tile types to not block light sources
- Camera Tweaks Controller
  - can disable the automatic camera offset applied in some player states such as red bubbles and feathers, as well as disable the camera updating entirely
- Formation Backdrop Color Controller
  - lets you change the colour of the screen darkening effect that gets applied when you collect a crystal heart or cassette
- JumpThrus Apply LiftSpeed Controller
  - makes moving jumpthrough-like entities give you liftboost the same way moving solids do
- Spring Speed Threshold Controller
  - allows you to change the speed threshold for springs to bounce you
- Ice Zip Mover
  - from LUPIN THE NEGATIVES from ssc2026. combination ice crumble block-zip mover entity
- Taiko Drum
  - from echoing, the valley sings from ssc2026. a drum that emits sound waves when dashed into, which can interact with other entities
- Taiko Drum Controller
  - from echoing, the valley sings from ssc2026. a controller for the visuals of taiko drums
- Sound Wave Reflector
  - from echoing, the valley sings from ssc2026. reflects incoming sound waves
- Sound Wave Barrier
  - from echoing, the valley sings from ssc2026. invisible, destroys incoming sound waves
- Blossom Block
  - from echoing, the valley sings from ssc2026. a block that gets destroyed when hit by a sound wave
- Blossom Block Controller
  - from echoing, the valley sings from ssc2026. a controller for the visuals of blossom blocks
- Flag Custom Core Message
  - a custom core message that interacts with flags
- Don't Lose Seeds Underwater Controller
  - a controller that stops strawberry seeds from being lost if the player touches the ground underwater
- Linked Ice Ball Block
  - from fledgling from rival contest. a block that breaks when all of its attached ice balls are broken

for all the controllers listed here, just place it in the room where you want its effect. all of the gameplay-related ones have flag fields to only be active when a certain flag is set, and all of them have the ability to work across the entire map (letting you only place them once) with the "Global" attribute.

### Triggers

- Parallax Fade Trigger
  - allows you to fade alpha/color of a parallax. note that you need to reset it after every save and quit
- Non-Persistent Flag Trigger
  - allows you to set a flag that will not persist through a save and quit

### Screen Wipes

- Curve Sweep
  - a screen wipe that hides/reveals the level as a sweep along a curve
  - in-game editor coming soon
  - example .meta.yaml:
    ```yaml
    # you can place this after any existing stuff
    aonHelperMetadata: # contains all metadata relevant to aon helper
      CurveWipeSettings: # contains the settings for the Curve Sweep wipe, any of these can be omitted and the default will be used instead
        Resolution: 16 # how many polygons make up each curve segment, default is 16
        Points: # list of (x, y) points to form the curve as a cubic bezier spline ((0, 0) is the top-left of the screen, (1920, 1080) is the bottom-right of the screen), default forms a sideways S path
          - X: -300
            Y: 540
          - X: 150
            Y: 750
          - X: 650
            Y: 750
          - X: 960
            Y: 540
          - X: 1270
            Y: 330
          - X: 1770
            Y: 330
          - X: 2220
            Y: 540
        FromHeight: 0 # the initial thickness of the curve, default is 0
        ToHeight: 500 # the final thickness of the curve before it expands to completely cover the screen, default is 500
    ```

if you want to report any bugs or suggest any features then dm me on discord (`@aonkeeper4`).
you can also make a pull request to/issue on this repo and i will probably see it
