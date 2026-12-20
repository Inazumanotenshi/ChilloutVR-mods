# Theming AdvActionMenu

How to restyle the AdvActionMenu wheel with your own CSS. Written for AdvActionMenu 0.3.1

## Where your CSS goes

### With MenuCSSLoader (recommended)

AdvActionMenu loads the CSS files of the current [MenuCSSLoader](https://github.com/kafeijao/Kafe_CVR_Mods/tree/master/MenuCSSLoader) theme. Add a folder `ActionMenu` to your theme, next to `MainMenu`, `QuickMenu` and `Keyboard`:

```
ChilloutVR\UserData\MenuCSSLoader\<theme name>\
├── MainMenu\
├── QuickMenu\
├── Keyboard\
└── ActionMenu\      <- CSS for AdvActionMenu
    └── my-theme.css
```

- All `.css` files in that folder are loaded, sorted by name
- They are loaded after the menu's own stylesheet, so your rules win when they have the same specificity
- `url(...)` in your CSS is relative to the CSS file, so images can live in the theme folder
- When the theme is switched in MenuCSSLoader, AdvActionMenu switches too
- Players can turn this off with the setting "MenuCSSLoader theme" in AdvActionMenu
- MenuCSSLoader is optional. Without it, AdvActionMenu looks like before

### Without MenuCSSLoader

The menu also loads an optional `custom.css` from its own folder:

```
ChilloutVR\ChilloutVR_Data\StreamingAssets\Cohtml\UIResources\AdvActionMenu\custom.css
```

AdvActionMenu only overwrites its own files there, so `custom.css` survives updates. Theme files from MenuCSSLoader are loaded after it

## Reloading

- `F5` loads the theme files again (same key as MenuCSSLoader). The files are applied the next time the menu is open
- `F3` (desktop) reloads the whole menu page, including `custom.css`. The key can be changed in the AdvActionMenu settings ("Reload binding")

## Page structure

The canvas is 500 x 630 px: 130 px at the top for the number pad text box, the 500 x 500 px menu below

```
#stage
├── #actionmenu                 the main wheel
│   ├── .segments
│   │   └── .segment            one tile per item (.active, .hover)
│   ├── .inside                 center hexagon
│   ├── .items
│   │   └── .item               one per entry (.center-item = back button, .hover)
│   │       ├── img.icon
│   │       └── .label
│   └── .joystick               cursor dot
├── #widget-radial              slider (0-100 % etc.)
│   ├── .arc  .inside  .center  .indicator > .joystick, .value
├── #widget-j2d                 2D joystick
│   ├── .w-header > .w-meta (.w-name, .w-current), .w-box (.w-value)
│   ├── .j2d-bg  .j2d-axis-x  .j2d-axis-y  .j2d-ring
│   ├── .j2d-guide-v  .j2d-guide-h  .triangles > .triangle
│   └── .j2d-marker > .j2d-marker-inner
├── #hud-info                   clock and FPS above the wheel
│   └── .hud-left  .hud-right
├── #debug-footer               only in debug mode
│   └── .debug-left  .debug-right
└── #widget-numpad              number pad
    ├── .np-header > .np-meta (.np-name, .np-range), .np-box (.np-placeholder, .np-text, .np-caret)
    ├── .np-segments > .segment (.hover)
    ├── .np-labels > .np-key (.np-key-big), img.np-icon
    ├── .np-ok (.hover)  .np-ok-label
    └── .joystick
```

### Main wheel

![Main wheel with class names](docs/theming-menu.png)

### Number pad

![Number pad with class names](docs/theming-numpad.png)

### 2D joystick

![2D joystick with class names](docs/theming-joystick2d.png)

Not shown: the slider `#widget-radial` (same idea as the 2D joystick, with `.arc` as the filled part and `.value` as the number), `#hud-info` (clock and FPS in the top corners) and `#debug-footer`

## Variables

The easiest way to recolor everything. Override them in `:root`:

| Variable | Used for | Default |
|---|---|---|
| `--hex-base` | tiles, number pad keys | CVR panel color, 75 % |
| `--hex-hover` | hovered tile, slider and 2D joystick background | CVR panel color, 100 % |
| `--hex-center` | center hexagons | `rgba(24, 24, 24, 0.9)` |
| `--accent` | hovered active tile, OK button hover, joystick ring, 2D joystick guides and marker | CVR UI color, 100 % |
| `--accent-active` | active (toggled on) tile | CVR UI color, 88 % |
| `--accent-ok` | OK button of the number pad | CVR UI color, 85 % |
| `--accent-soft` | slider arc | CVR UI color, 80 % |

By default these follow the player's CVR UI colors. The mod writes those into `--cvr-accent`, `--cvr-base` and so on. Don't override the `--cvr-*` variables, override the ones above. No `!important` needed

## States

- `.segment.hover` is the selected tile, `.segment.active` a tile that is toggled on, `.segment.active.hover` both
- In the number pad: `.segment.hover` is the selected key, `.np-ok.hover` the OK button while it is selected
- `.hover` is also added to the hovered `.item` and to its `.icon` and `.label`
- `.center-item` marks the back button in the center
- Animation classes, added and removed by the script: `seg-pop`, `seg-fade`, `seg-close`, `seg-fade-out` on `.segment`, `label-pop`, `label-close` on `.item`, `.inside`, `.joystick`, `#hud-info` and `#debug-footer`. You can override their `@keyframes` (`seg_pop`, `seg_fade_in`, `seg_close`, `seg_fade_out`, `label_pop`, `label_close`)

## What the script controls

Some things are set inline by JavaScript. Keep that in mind, otherwise your rules seem to do nothing

- **Tile shapes:** every `.segment` gets a `clip-path` polygon calculated from the number of items. The hexagon shape itself can't be changed with CSS
- **Item positions:** `left`, `top` and rotation of each `.item` are calculated per menu. Don't override `left`, `top` or `transform` on `.item`
- **2D joystick arrows:** the color of each `.triangle` is set by script (accent color, stronger in the direction you push)
- **Animation delays:** `animation-delay` is set per tile and item

## Example

`UserData\MenuCSSLoader\<theme name>\ActionMenu\blue.css`

```css
/* colors */
:root {
    --hex-base: rgba(10, 20, 35, 0.8);
    --hex-hover: rgba(20, 40, 70, 1);
    --hex-center: rgba(10, 20, 35, 0.92);
    --accent: rgba(0, 170, 255, 1);
    --accent-active: rgba(0, 140, 220, 0.9);
    --accent-ok: rgba(0, 140, 220, 0.9);
    --accent-soft: rgba(0, 170, 255, 0.85);
}

/* labels */
.label {
    font-size: 18px;
    color: #cfe9ff;
    text-shadow: 0 0 6px rgba(0, 170, 255, 0.8);
}
.item .label.hover {
    color: #ffffff;
}

/* round icons */
#actionmenu .items .item .icon {
    border-radius: 50%;
}

/* clock and FPS */
#hud-info .hud-left, #hud-info .hud-right {
    color: #cfe9ff;
}
```

## Limits

- The menu runs in Cohtml (Gameface), which supports only part of CSS. If something doesn't work in the CVR main menu, it won't work here either
- Don't hide `.item`, `.segment` or `.joystick` completely, the wheel becomes unusable
- Class names and variables listed here are meant to stay. Anything not listed may change between versions
