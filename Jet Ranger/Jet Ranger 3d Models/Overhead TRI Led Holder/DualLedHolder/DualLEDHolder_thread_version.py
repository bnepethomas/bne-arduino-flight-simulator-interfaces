"""
Dual 3 mm LED holder + matching nut for Fusion 360 (tuned for FDM / PLA).

Geometry (Z up, panel underside at Z = 0, front = +Y):
  * Head under the panel with two angled LED bosses, flat underside
    (BASE_FLUSH) so it prints standing on its base with no supports.
  * Plain shank SHANK_LEN tall (sits in the 9.6 mm hole), then THREAD_LEN of
    modelled M9 x 1.25 (ISO coarse) thread with a lead-in chamfer.
  * 4.5 mm hex nut printed beside the holder, with countersunk entries.
  * Print clearance: thread faces on both parts are offset by
    THREAD_CLEARANCE so printed parts screw together.
  * Wire path: LED pocket -> leg slot + wire channel -> central bore ->
    out the top of the thread. The slot lets the LED legs pass the flange
    step; turn the LED so its legs line up with the slot.

Run: UTILITIES > ADD-INS > Scripts and Add-Ins > select script > Run.
All dimensions are in mm.
"""

import adsk.core
import adsk.fusion
import traceback
import math

# ----------------------------------------------------------------- parameters
HOLE_DIA         = 9.6    # mounting hole diameter (reference only)
SHANK_LEN        = 5.0    # plain shaft height above the head (inside the hole)
SHANK_DIA        = 9.3    # plain shaft diameter (clearance in the 9.6 hole)

THREAD_DESIG     = 'M9x1.25'  # 9.6 hole rounded down to M9; 1.25 = ISO coarse
THREAD_DIA       = 9.0    # major diameter of the external thread
THREAD_LEN       = 10.0   # threaded length above the shank
THREAD_CHAMFER   = 0.8    # lead-in chamfer at the top of the thread
THREAD_CLEARANCE = 0.15   # per-face print clearance on BOTH holder and nut
                          # (0.1 tight ... 0.2 loose); 0 = no offset

NUT_AF           = 14.0   # nut across flats
NUT_HEIGHT       = 4.5    # nut thickness
NUT_HOLE_DIA     = 7.65   # M9x1.25 internal minor diameter (before thread)
NUT_CSK          = 0.5    # countersink depth on each face (kept small on the
                          # 4.5 mm nut to leave ~3.5 mm of full thread)
NUT_X            = 25.0   # where the nut is placed (beside the holder)

HEAD_DIA         = 14.0   # disc under the panel (must be > HOLE_DIA)
HEAD_THICK       = 8.0    # disc thickness (BASE_FLUSH extends it further)

LED_SPLAY_DEG    = 60.0   # left/right of centreline (front view)
LED_TILT_DEG     = 75.0   # forward tilt toward +Y (side view)
LED_PIVOT_Z      = -6.0   # point on the centre axis the LED axes radiate from
LED_FACE_DIST    = 10.0   # pivot -> boss face distance along each LED axis
BOSS_DIA         = 7.6    # boss diameter around each LED (~1.75 mm wall, about 4
                          # perimeters with a 0.4 mm nozzle)

LED_POCKET_DIA   = 4.1    # 3 mm LED flange is ~3.8 mm; printed holes come out a
                          # little small, so 4.1 prints as a snug fit in PLA
LED_POCKET_DEPTH = 3.0    # face -> ledge depth (the LED sticks out ~2.3 mm)
LEAD_CHANNEL_DIA = 2.6    # round channel behind the pocket for wires/solder
                          # joints (smaller than the 3.8 mm flange)
LEG_SLOT_LEN     = 4.8    # leg slot, long direction: both legs (2.54 mm pitch,
                          # ~3.1 mm outside span) pass with room to spare
LEG_SLOT_W       = 1.8    # leg slot, narrow direction: < 3.8 mm flange, so the
                          # flange sits on the step either side of the slot
LEG_SLOT_UPRIGHT = True   # True: slot long axis in the up/down plane (small
                          # bridges, prints cleanest). False: slot runs sideways.
WIRE_BORE_DIA    = 4.5    # central bore for the legs / 4 wires
                          # (leaves ~1.3 mm wall under the thread root)

BASE_FLUSH       = True   # flat underside level with the bottom of the LED
                          # bosses, so it prints standing up with no supports

NOTCH_ENABLE     = True   # small front (+Y) mark in the top face of the thread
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
        intersect = adsk.fusion.BooleanTypes.IntersectionBooleanType
        notes = []

        def P(x, y, z):  # mm -> Fusion internal cm
            return adsk.core.Point3D.create(x / 10.0, y / 10.0, z / 10.0)

        def cyl(a, b, dia, dia2=None):
            if dia2 is None:
                dia2 = dia
            return tbm.createCylinderOrCone(P(*a), dia / 20.0, P(*b), dia2 / 20.0)

        def box(center, ldir, length, width, height):
            lx, ly = ldir
            return tbm.createBox(adsk.core.OrientedBoundingBox3D.create(
                P(*center),
                adsk.core.Vector3D.create(lx, ly, 0),
                adsk.core.Vector3D.create(-ly, lx, 0),
                length / 10.0, width / 10.0, height / 10.0))

        def along(origin, d, t):
            return (origin[0] + d[0] * t, origin[1] + d[1] * t, origin[2] + d[2] * t)

        thread_bot = SHANK_LEN
        top_z = SHANK_LEN + THREAD_LEN

        # ================================================== holder body
        # plain shank + threaded section (cylinder + lead-in cone)
        body = cyl((0, 0, 0), (0, 0, thread_bot), SHANK_DIA)
        tbm.booleanOperation(
            body, cyl((0, 0, thread_bot - 0.01), (0, 0, top_z - THREAD_CHAMFER), THREAD_DIA), union)
        tbm.booleanOperation(
            body, cyl((0, 0, top_z - THREAD_CHAMFER), (0, 0, top_z),
                      THREAD_DIA, THREAD_DIA - 2 * THREAD_CHAMFER), union)
        # head disc
        tbm.booleanOperation(body, cyl((0, 0, 0), (0, 0, -HEAD_THICK), HEAD_DIA), union)

        # LED directions
        tx = math.tan(math.radians(LED_SPLAY_DEG))
        ty = math.tan(math.radians(LED_TILT_DEG))
        pivot = (0.0, 0.0, LED_PIVOT_Z)
        dirs = []
        for side in (-1.0, 1.0):
            v = (side * tx, ty, -1.0)
            n = math.sqrt(v[0] ** 2 + v[1] ** 2 + v[2] ** 2)
            dirs.append((v[0] / n, v[1] / n, v[2] / n))

        # bosses
        for d in dirs:
            tbm.booleanOperation(
                body, cyl(along(pivot, d, -2.0), along(pivot, d, LED_FACE_DIST), BOSS_DIA), union)

        # flush base
        if BASE_FLUSH:
            r = BOSS_DIA / 2.0
            base_z = -HEAD_THICK
            for d in dirs:
                face_z = LED_PIVOT_Z + d[2] * LED_FACE_DIST
                base_z = min(base_z, face_z - r * math.sqrt(max(0.0, 1.0 - d[2] ** 2)))
            tbm.booleanOperation(body, cyl((0, 0, 0), (0, 0, base_z), HEAD_DIA), union)
            for d in dirs:
                hl = math.hypot(d[0], d[1])
                if hl < 1e-6:
                    continue
                hx, hy = d[0] / hl, d[1] / hl
                face_z = LED_PIVOT_Z + d[2] * LED_FACE_DIST
                s0 = -1.0
                s1 = LED_FACE_DIST * hl - r * abs(d[2]) - 0.2
                top = face_z
                if s1 <= s0 or top <= base_z:
                    continue
                sc = (s0 + s1) / 2.0
                tbm.booleanOperation(
                    body, box((hx * sc, hy * sc, (top + base_z) / 2.0), (hx, hy),
                              s1 - s0, BOSS_DIA, top - base_z), union)
            big = 200.0
            tbm.booleanOperation(body, box((0, 0, base_z - big / 2.0), (1, 0), big, big, big), cut)

        # LED pockets and lead channels
        for d in dirs:
            pocket_start = LED_FACE_DIST - LED_POCKET_DEPTH
            tbm.booleanOperation(
                body, cyl(along(pivot, d, pocket_start),
                          along(pivot, d, LED_FACE_DIST + 1.0), LED_POCKET_DIA), cut)
            tbm.booleanOperation(
                body, cyl(along(pivot, d, -1.5),
                          along(pivot, d, pocket_start + 0.01), LEAD_CHANNEL_DIA), cut)

            # leg slot: runs the full channel length so the legs pass straight
            # through the flange step and on to the wire bore
            wl = math.hypot(d[0], d[1])
            w = (-d[1] / wl, d[0] / wl, 0.0) if wl > 1e-6 else (1.0, 0.0, 0.0)
            u = (d[1] * w[2] - d[2] * w[1],
                 d[2] * w[0] - d[0] * w[2],
                 d[0] * w[1] - d[1] * w[0])
            a_dir, b_dir = (u, w) if LEG_SLOT_UPRIGHT else (w, u)
            s0, s1 = -1.5, pocket_start + 0.3
            c = along(pivot, d, (s0 + s1) / 2.0)
            # OrientedBoundingBox3D: length along d, width along b_dir,
            # height along d x b_dir (= +/- a_dir)
            slot = tbm.createBox(adsk.core.OrientedBoundingBox3D.create(
                P(*c),
                adsk.core.Vector3D.create(*d),
                adsk.core.Vector3D.create(*b_dir),
                (s1 - s0) / 10.0, LEG_SLOT_W / 10.0, LEG_SLOT_LEN / 10.0))
            tbm.booleanOperation(body, slot, cut)

        # central wire bore (starts a little below the pivot so the legs have
        # room to turn from the lead channels into the bore)
        tbm.booleanOperation(
            body, cyl((0, 0, LED_PIVOT_Z - 1.0), (0, 0, top_z + 1.0), WIRE_BORE_DIA), cut)

        # front mark in the top face (stays above the threaded cylinder)
        if NOTCH_ENABLE:
            ry = (WIRE_BORE_DIA / 2.0 + THREAD_DIA / 2.0 - THREAD_CHAMFER) / 2.0
            tbm.booleanOperation(body, box((0, ry, top_z), (1, 0), 1.0, 1.0, 1.0), cut)

        # ================================================== nut body
        nut = None
        for a in (0.0, 60.0, 120.0):
            ar = math.radians(a)
            slab = box((NUT_X, 0, NUT_HEIGHT / 2.0), (math.cos(ar), math.sin(ar)),
                       NUT_AF * 2.0, NUT_AF, NUT_HEIGHT)
            if nut is None:
                nut = slab
            else:
                tbm.booleanOperation(nut, slab, intersect)
        tbm.booleanOperation(
            nut, cyl((NUT_X, 0, -1.0), (NUT_X, 0, NUT_HEIGHT + 1.0), NUT_HOLE_DIA), cut)
        # 45 deg countersinks: radius shrinks 1:1 with depth, reaching the hole
        # radius at NUT_CSK deep (cone continues 0.2 mm into the hole)
        csk_big = NUT_HOLE_DIA + 2 * NUT_CSK
        csk_small = NUT_HOLE_DIA - 0.4
        tbm.booleanOperation(
            nut, cyl((NUT_X, 0, -0.05), (NUT_X, 0, NUT_CSK + 0.2), csk_big + 0.1, csk_small), cut)
        tbm.booleanOperation(
            nut, cyl((NUT_X, 0, NUT_HEIGHT + 0.05), (NUT_X, 0, NUT_HEIGHT - NUT_CSK - 0.2),
                     csk_big + 0.1, csk_small), cut)

        # ================================================== add to design
        try:
            occ = design.rootComponent.occurrences.addNewComponent(adsk.core.Matrix3D.create())
            comp = occ.component
            try:
                comp.name = 'Dual LED Holder'
            except Exception:
                pass
        except Exception:
            comp = design.rootComponent

        n_before = comp.bRepBodies.count
        if design.designType == adsk.fusion.DesignTypes.ParametricDesignType:
            bf = comp.features.baseFeatures.add()
            bf.startEdit()
            comp.bRepBodies.add(body, bf)
            comp.bRepBodies.add(nut, bf)
            bf.finishEdit()
            try:
                bf.name = 'LED Holder + Nut'
            except Exception:
                pass
        else:
            comp.bRepBodies.add(body)
            comp.bRepBodies.add(nut)

        new_bodies = [comp.bRepBodies.item(i) for i in range(n_before, comp.bRepBodies.count)]

        def find_cyl_face(dia_mm, cx_mm):
            for b in new_bodies:
                for f in b.faces:
                    g = f.geometry
                    if g.objectType != adsk.core.Cylinder.classType():
                        continue
                    if abs(g.radius * 20.0 - dia_mm) > 0.01:
                        continue
                    ax = g.axis
                    if abs(abs(ax.z) - ax.length) > 1e-6:
                        continue
                    if abs(g.origin.x * 10.0 - cx_mm) > 0.01 or abs(g.origin.y * 10.0) > 0.01:
                        continue
                    return b, f
            return None, None

        holder_body, holder_face = find_cyl_face(THREAD_DIA, 0.0)
        nut_body, nut_face = find_cyl_face(NUT_HOLE_DIA, NUT_X)
        try:
            if holder_body:
                holder_body.name = 'LED Holder'
            if nut_body:
                nut_body.name = 'M9 Nut'
        except Exception:
            pass

        # ================================================== threads
        threads = comp.features.threadFeatures
        tq = threads.threadDataQuery
        ttype = tq.defaultMetricThreadType

        def faces_of(face):
            oc = adsk.core.ObjectCollection.create()
            oc.add(face)
            return oc

        def make_thread(face, internal, dia_mm, cls):
            if face is None:
                notes.append('Could not find the {} cylinder to thread.'.format(
                    'nut' if internal else 'holder'))
                return None
            desig = THREAD_DESIG
            feat = None
            try:
                info = threads.createThreadInfo(internal, ttype, desig, cls)
                inp = threads.createInput(faces_of(face), info)
                inp.isFullLength = True
                inp.isModeled = True
                feat = threads.add(inp)
            except Exception:
                feat = None
            if feat is None:
                ok, rd, rc = tq.recommendThreadData(dia_mm / 10.0, internal, ttype)
                if ok:
                    info = threads.createThreadInfo(internal, ttype, rd, rc)
                    inp = threads.createInput(faces_of(face), info)
                    inp.isFullLength = True
                    inp.isModeled = True
                    feat = threads.add(inp)
                    notes.append('{} thread used {} instead of {}.'.format(
                        'Nut' if internal else 'Holder', rd, desig))
            return feat

        male = make_thread(holder_face, False, THREAD_DIA, '6g')
        female = make_thread(nut_face, True, NUT_HOLE_DIA, '6H')

        # ================================================== print clearance
        if THREAD_CLEARANCE > 0:
            for feat, label in ((male, 'holder'), (female, 'nut')):
                if feat is None:
                    continue
                try:
                    faces = [f for f in feat.faces]
                    if not faces:
                        raise RuntimeError('no faces')
                    ofs = comp.features.offsetFacesFeatures
                    oi = ofs.createInput(faces, adsk.core.ValueInput.createByReal(
                        -THREAD_CLEARANCE / 10.0))
                    ofs.add(oi)
                except Exception:
                    notes.append('Could not add print clearance to the {} thread - use '
                                 'Modify > Offset Face on its thread faces '
                                 '(-{} mm).'.format(label, THREAD_CLEARANCE))

        app.activeViewport.fit()
        msg = ('Dual LED holder and M9 nut created.\n'
               'Panel underside is at Z=0, front is +Y.')
        if notes:
            msg += '\n\nNotes:\n- ' + '\n- '.join(notes)
        ui.messageBox(msg)

    except Exception:
        if ui:
            ui.messageBox('Failed:\n{}'.format(traceback.format_exc()))
