"""
Triple 5 mm LED holder that slides onto an L-shaped steel angle (Fusion 360).

Rail (all mm): RAIL_LEG x RAIL_LEG x RAIL_T equal angle running along X.
  * Horizontal leg: Y = 0 .. RAIL_LEG (free edge at +Y), Z = 0 .. RAIL_T.
  * Vertical leg rises from the corner: Y = 0 .. RAIL_T, Z = 0 .. RAIL_LEG.

Holder:
  * Slides on sideways (in -Y) over the free edge of the horizontal leg.
  * Top jaw rests on the leg and stops short of the vertical leg (clears the
    root radius).
  * Friction fit: the bottom jaw is a spring arm with a raised grip pad that
    presses the leg up against the top jaw (GRIP of interference). Nothing
    goes past Y = 0, because the angle's outer face sits against a wall.
  * LED head hangs below the bottom jaw (with a gap so the jaw can flex).
    Two LEDs point in opposite directions along the rail (+X and -X),
    LED_DOWN_DEG below horizontal; a third points forward (+Y, away from the
    wall), LED3_DOWN_DEG below horizontal, beside the cable hole.
  * Wires: pocket -> leg slot + channel -> central bore -> out the back face
    (+Y, the side away from the rail).
  * The body is a constant profile along X apart from the LED holes. Print it
    standing on one X end face: no supports, and the layers run along the
    spring jaw so it won't split.

Run: UTILITIES > ADD-INS > Scripts and Add-Ins > select script > Run.
"""

import adsk.core
import adsk.fusion
import traceback
import math

# ----------------------------------------------------------------- parameters
RAIL_LEG         = 12.0   # angle leg length (both legs)
RAIL_T           = 3.0    # angle thickness
CLEAR            = 0.15   # clearance around the rail
ROOT_CLEAR       = 1.5    # top jaw stops this far from the vertical leg
                          # (clears the angle's inside root radius)

CLIP_LEN         = 28.0   # length along the rail (= print height); 28 leaves
                          # room for 5 mm LED pockets beside the cable hole
JAW_T            = 2.0    # top jaw thickness
BACK_T           = 3.0    # back wall thickness (beyond the free edge)
SPRING_T         = 1.8    # bottom spring jaw thickness
JAW_TIP_Y        = 0.5    # spring jaw tip: stays this far in from the wall
SPRING_GAP       = 0.5    # spring jaw top sits this far below the rail
GRIP             = 0.3    # interference: the pad rises this far above the
                          # rail's underside (0.2 = lighter, 0.4 = tighter)
PAD_W            = 2.5    # grip pad length (Y), at the jaw tip
PAD_RAMP         = 1.2    # lead-in ramp on the pad's leading edge
FLEX_GAP         = 1.5    # gap under the spring jaw (must be > GRIP)

HEAD_Y0          = 1.0    # LED head starts here
HEAD_H           = 12.25  # LED head height (fits 5 mm LED pockets + cable hole)

LED_DOWN_DEG     = 13.7   # LED angle below horizontal (same as the old holder)
LED_PIVOT_DROP   = 3.55   # LED axes cross this far below the head top
LED_POCKET_DIA   = 6.1    # 5 mm LED flange is ~5.8 mm; prints as a snug fit
LED_POCKET_DEPTH = 4.0    # face -> ledge depth (5 mm LED sticks out ~4.6 mm)
LEAD_CHANNEL_DIA = 4.0    # short throat right behind each pocket (smaller
                          # than the 5.8 mm flange, so the LED seats)
THROAT_LEN       = 1.0    # throat length; behind it the channel opens out
WIRE_CHANNEL_DIA = 4.5    # wider wire channel from the throat inward
GALLERY_DIA      = 5.0    # direct passage from the front LED to the cable hole
GALLERY_DY       = -1.0   # gallery shifted toward the wall, clear of the
                          # front LED's seat
LEG_SLOT_LEN     = 4.8    # leg slot, long direction
LEG_SLOT_W       = 1.8    # leg slot, narrow direction (< 5.8 mm flange)
LEG_SLOT_UPRIGHT = True   # True: legs one above the other
WIRE_BORE_DIA    = 8.0    # cable hole: joins both channels, exits the back (+Y) face
WIRE_BORE_DROP   = 1.5    # cable hole centre sits this far below the LED pivot
WIRE_BORE_X      = -4.5   # cable hole offset along the rail (clear of the front LED)

LED3_ENABLE      = True   # third LED facing forward (+Y, away from the wall)
LED3_DOWN_DEG    = 13.7   # its angle below horizontal
LED3_X           = 4.5    # its offset along the rail (opposite the cable hole)
# -----------------------------------------------------------------------------


def run(context):
    ui = None
    try:
        app = adsk.core.Application.get()
        ui = app.userInterface
        design = adsk.fusion.Design.cast(app.activeProduct)
        if not design:
            ui.messageBox('Open a Fusion Design workspace first.')
            return

        tbm = adsk.fusion.TemporaryBRepManager.get()
        union = adsk.fusion.BooleanTypes.UnionBooleanType
        cut = adsk.fusion.BooleanTypes.DifferenceBooleanType
        L = CLIP_LEN

        def P(x, y, z):  # mm -> cm
            return adsk.core.Point3D.create(x / 10.0, y / 10.0, z / 10.0)

        def cyl(a, b, dia):
            return tbm.createCylinderOrCone(P(*a), dia / 20.0, P(*b), dia / 20.0)

        def yz_box(y0, y1, z0, z1):
            return tbm.createBox(adsk.core.OrientedBoundingBox3D.create(
                P(0, (y0 + y1) / 2, (z0 + z1) / 2),
                adsk.core.Vector3D.create(1, 0, 0),
                adsk.core.Vector3D.create(0, 1, 0),
                L / 10.0, (y1 - y0) / 10.0, (z1 - z0) / 10.0))

        def yz_tilted_box(center_yz, t, w, h):
            # width w along unit t=(ty,tz) in YZ, height h along X x t
            ty, tz = t
            return tbm.createBox(adsk.core.OrientedBoundingBox3D.create(
                P(0, center_yz[0], center_yz[1]),
                adsk.core.Vector3D.create(1, 0, 0),
                adsk.core.Vector3D.create(0, ty, tz),
                (L + 2) / 10.0, w / 10.0, h / 10.0))

        # key levels
        y_back0 = RAIL_LEG + CLEAR                 # inside of back wall
        y_back1 = y_back0 + BACK_T
        y_top0 = RAIL_T + ROOT_CLEAR               # top jaw tip
        z_top0 = RAIL_T                            # top jaw underside (rail
                                                   # is pinched against it)
        z_top1 = z_top0 + JAW_T
        z_spr1 = -SPRING_GAP                       # spring jaw top
        z_spr0 = z_spr1 - SPRING_T
        y_tip = JAW_TIP_Y                          # spring jaw tip
        z_head1 = z_spr0 - FLEX_GAP
        z_head0 = z_head1 - HEAD_H

        # ---------------------------------------------- clip profile
        body = yz_box(y_back0 - 0.01, y_back1, z_head0, z_top1)          # back wall
        tbm.booleanOperation(body, yz_box(y_top0, y_back0 + 0.01, z_top0, z_top1), union)   # top jaw
        tbm.booleanOperation(body, yz_box(y_tip, y_back0 + 0.01, z_spr0, z_spr1), union)  # spring jaw
        tbm.booleanOperation(body, yz_box(y_tip, y_tip + PAD_W, z_spr1 - 0.01, GRIP), union)  # grip pad
        tbm.booleanOperation(body, yz_box(HEAD_Y0, y_back0 + 0.01, z_head0, z_head1), union)  # LED head

        # pad lead-in ramp on its leading (-Y) edge, so the rail's free edge
        # pushes the spring jaw down as the holder slides on
        a = (y_tip, z_spr1 + 0.05)
        b = (y_tip + PAD_RAMP, GRIP + 0.01)
        ty, tz = b[0] - a[0], b[1] - a[1]
        ln = math.hypot(ty, tz)
        ty, tz = ty / ln, tz / ln
        n = (-tz, ty)                      # points -Y / +Z (outside the ramp)
        m = ((a[0] + b[0]) / 2.0, (a[1] + b[1]) / 2.0)
        tbm.booleanOperation(body, yz_tilted_box((m[0] + n[0] * 1.5, m[1] + n[1] * 1.5),
                                                 (ty, tz), ln + 2.0, 3.0), cut)

        # small lead-in chamfer on the top jaw tip (eases the free edge in)
        a2 = (y_top0, z_top0 + 0.5)
        b2 = (y_top0 + 0.5, z_top0)
        ty2, tz2 = b2[0] - a2[0], b2[1] - a2[1]
        ln2 = math.hypot(ty2, tz2)
        ty2, tz2 = ty2 / ln2, tz2 / ln2
        n2 = (tz2, -ty2)                   # points -Y / -Z (outside)
        m2 = ((a2[0] + b2[0]) / 2.0, (a2[1] + b2[1]) / 2.0)
        tbm.booleanOperation(body, yz_tilted_box((m2[0] + n2[0] * 1.5, m2[1] + n2[1] * 1.5),
                                                 (ty2, tz2), ln2 + 2.0, 3.0), cut)

        # ---------------------------------------------- LEDs along +/-X
        a_dn = math.radians(LED_DOWN_DEG)
        yp = (HEAD_Y0 + y_back1) / 2.0
        zp = z_head1 - LED_PIVOT_DROP
        pivot = (0.0, yp, zp)
        ca, sa = math.cos(a_dn), math.sin(a_dn)
        dirs = [(ca, 0.0, -sa), (-ca, 0.0, -sa)]
        s_face = (L / 2.0) / ca            # axis distance to the end face

        def along(d, t):
            return (pivot[0] + d[0] * t, pivot[1] + d[1] * t, pivot[2] + d[2] * t)

        def led_hole(origin, d, s_face_d):
            """Pocket + channel + leg slot along unit d from origin."""
            def at(t):
                return (origin[0] + d[0] * t, origin[1] + d[1] * t, origin[2] + d[2] * t)
            ps = s_face_d - LED_POCKET_DEPTH
            tbm.booleanOperation(body, cyl(at(ps), at(s_face_d + 2.0), LED_POCKET_DIA), cut)
            # throat behind the ledge, then a wider channel for the wires
            tbm.booleanOperation(body, cyl(at(ps - THROAT_LEN - 0.01), at(ps + 0.01), LEAD_CHANNEL_DIA), cut)
            tbm.booleanOperation(body, cyl(at(-0.5), at(ps - THROAT_LEN), WIRE_CHANNEL_DIA), cut)
            # 'up' = vertical component perpendicular to d
            k = d[2]
            up = (-k * d[0], -k * d[1], 1.0 - k * d[2])
            ul = math.sqrt(sum(c * c for c in up))
            up = tuple(c / ul for c in up)
            side = (-d[1], d[0], 0.0)
            sl = math.hypot(side[0], side[1]) or 1.0
            side = (side[0] / sl, side[1] / sl, 0.0)
            a_dir = up if LEG_SLOT_UPRIGHT else side
            span = max(0.0, LEG_SLOT_LEN - LEG_SLOT_W)
            steps = max(1, int(math.ceil(span / 0.25)))
            for i in range(steps + 1):
                off = -span / 2.0 + span * i / steps
                p0 = at(-0.5)
                p1 = at(ps + 0.3)
                p0 = tuple(p0[j] + a_dir[j] * off for j in range(3))
                p1 = tuple(p1[j] + a_dir[j] * off for j in range(3))
                tbm.booleanOperation(body, cyl(p0, p1, LEG_SLOT_W), cut)

        for d in dirs:
            led_hole(pivot, d, s_face)

        # third LED: forward (+Y, away from the wall) and down. Its channel
        # starts on the +X LED's channel at x = LED3_X, so all wiring joins.
        if LED3_ENABLE:
            a3 = math.radians(LED3_DOWN_DEG)
            d3 = (0.0, math.cos(a3), -math.sin(a3))
            sx = LED3_X / ca
            origin3 = along(dirs[0] if LED3_X >= 0 else dirs[1], abs(sx))
            s3 = (y_back1 - origin3[1]) / d3[1]
            led_hole(origin3, d3, s3)

            # wire gallery: a straight, wide passage along the rail from
            # the front LED's channel to the cable hole
            zb_g = zp - WIRE_BORE_DROP
            x_end = LED3_X + (WIRE_CHANNEL_DIA / 2.0 if LED3_X >= WIRE_BORE_X else -WIRE_CHANNEL_DIA / 2.0)
            yg = yp + GALLERY_DY
            tbm.booleanOperation(body, cyl((x_end, yg, zb_g), (WIRE_BORE_X, yg, zb_g), GALLERY_DIA), cut)

        # wire bore out of the back (+Y) face, away from the rail
        zb = zp - WIRE_BORE_DROP
        tbm.booleanOperation(body, cyl((WIRE_BORE_X, yp - 0.5, zb), (WIRE_BORE_X, y_back1 + 1.0, zb), WIRE_BORE_DIA), cut)

        # ---------------------------------------------- add to design
        try:
            occ = design.rootComponent.occurrences.addNewComponent(adsk.core.Matrix3D.create())
            comp = occ.component
            try:
                comp.name = 'Dual LED Angle Clip'
            except Exception:
                pass
        except Exception:
            comp = design.rootComponent

        n_before = comp.bRepBodies.count
        if design.designType == adsk.fusion.DesignTypes.ParametricDesignType:
            bf = comp.features.baseFeatures.add()
            bf.startEdit()
            comp.bRepBodies.add(body, bf)
            bf.finishEdit()
            try:
                bf.name = 'Dual LED Angle Clip'
            except Exception:
                pass
        else:
            comp.bRepBodies.add(body)
        try:
            for i in range(n_before, comp.bRepBodies.count):
                comp.bRepBodies.item(i).name = 'Dual LED Angle Clip'
        except Exception:
            pass

        app.activeViewport.fit()
        ui.messageBox('Dual LED angle clip created.\n'
                      'Rail runs along X; horizontal leg Y=0..{0:g}, Z=0..{1:g}; '
                      'vertical leg at Y=0..{1:g}.\n'
                      'LEDs point +X, -X and forward (+Y), {2:.1f} deg down. Wires exit the back (+Y).'
                      .format(RAIL_LEG, RAIL_T, LED_DOWN_DEG))

    except Exception:
        if ui:
            ui.messageBox('Failed:\n{}'.format(traceback.format_exc()))
