using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_silicon_ai_AiLens;

[assembly: DmPortType(typeof(Anomaly.Core.Tg.datum_ai_lens))]

namespace Anomaly.Core.Tg;

// DEVIATION(DV1113): the optional station AI lens uses the normal camera list and main eye.
// Only the server selects destinations. The private tgui carries the mount and bounded look.
public partial class datum_controller_subsystem_cameras : datum_controller_subsystem
{
    internal bool LensAvailable(obj_machinery_camera camera, DmList networks)
        => !QDELETED(camera) && camera.loc is turf && Dm.@in(camera, cameras)
            && is_camera_available(camera, networks, null) && Dm.truthy(camera.can_use())
            && is_visible_by_cameras(camera);
}

public partial class mob_living_silicon_ai : mob_living_silicon
{
    private datum_ai_lens _lens;
    private obj_machinery_camera _mount;
    private float _pan, _tilt;
    private float _lastStep = -1;
    internal bool LensActive => _lens != null;
    public event Action<obj_machinery_camera> LensLightChanged;

    private bool CanLook => client != null && client.mob == this && !QDELETED(eyeobj) && isturf(loc)
        && stat == STABLE && !Dm.truthy(incapacitated) && !Dm.truthy(aiRestorePowerRoutine)
        && !Dm.truthy(remote_control) && !Dm.truthy(deployed_shell);

    // Replication reads these fields outside World.Current. The eye phase and each action
    // validate the selection inside the simulation, including network and chunk coverage.
    public obj_machinery_camera LensCamera => _lens != null && _mount != null && _mount.gc_destroyed == null
        && _mount.camera_enabled != 0 && ((int)_mount.machine_stat & EMPED) == 0
        && client != null && client.eye == eyeobj && eyeobj != null && eyeobj.gc_destroyed == null
        && stat == STABLE && incapacitated == 0 && aiRestorePowerRoutine == 0 && deployed_shell == null ? _mount : null;

    internal bool LensValid => LensCamera is { } camera && CanLook && camera.loc == eyeobj.loc
        && SScameras.LensAvailable(camera, network);

    // CameraViewPose.Of looks away from the wall. Godot yaw increases west from north.
    public float LensYaw => MountYaw((int)(_mount?.dir ?? 0)) + _pan;
    public float LensPitch => (_mount?.dir == 0 ? 0f : -0.35f) + _tilt;
    public bool LensLightOn => camera_light_on != 0 && LensCamera is { } camera
        && camera.internal_light != 0 && lit_cameras.Find(camera) != 0;

    internal static float MountYaw(int direction)
    {
        int x = ((direction & 4) != 0 ? 1 : 0) - ((direction & 8) != 0 ? 1 : 0);
        int y = ((direction & 1) != 0 ? 1 : 0) - ((direction & 2) != 0 ? 1 : 0);
        return MathF.Atan2(x, -y);
    }

    private async DmTask ChooseLens()
    {
        if (!CanLook)
            return;
        DmList list = SScameras.get_available_camera_by_tag_list(network);
        DmList usable = Dm.list();
        foreach (object tag in Dm.each(list))
            if (list[tag] is obj_machinery_camera camera && Dm.truthy(camera.can_use()))
                usable.Add(tag);
        object choice = await tgui_input_list(this, I18n.T(Tx.choose_a_camera_lens), I18n.T(Tx.camera_only_view), usable);
        if (choice != null && _lens == null && list[choice] is obj_machinery_camera chosen)
            await StartLens(chosen);
    }

    internal async DmTask StartLens(obj_machinery_camera camera)
    {
        if (_lens != null || !CanLook || !SScameras.LensAvailable(camera, network)
            || client.eye != eyeobj && client.eye != this && !(Dm.truthy(multicam_on) && client.eye == GLOB.ai_camera_room_landmark))
            return;
        select_main_multicam_window(null);
        _lens = Dm.@new<datum_ai_lens>();
        _lens.Owner = this;
        _lastStep = -1;
        if (!SelectLens(camera) || !Dm.truthy(await _lens.Open()))
        {
            StopLens();
            return;
        }
        to_chat(this, span_notice(I18n.T(Tx.camera_only_view_use_movement_keys_to)));
    }

    private bool SelectLens(obj_machinery_camera next)
    {
        if (!CanLook || _mount != null && !LensValid || !SScameras.LensAvailable(next, network))
            return false;
        var prior = _mount;
        _mount = next;
        _pan = _tilt = 0f;
        ai_tracking_tool.reset_tracking();
        if (Dm.truthy(multicam_on))
            Waiting.NoSleep(client.set_eye(eyeobj));
        eyeobj.setLoc(get_turf(next));
        if (!LensValid)
        {
            StopLens();
            return false;
        }
        if (prior != next && prior != null)
            LensLightChanged?.Invoke(prior);
        LensLightChanged?.Invoke(next);
        _lens.Refresh();
        return true;
    }

    private void ReleaseCameraLight(obj_machinery_camera camera)
    {
        // Togglelight checks all AIs, including us. Only the final owner extinguishes the lamp.
        Dm.remove(ref lit_cameras, camera);
        if (!QDELETED(camera))
            camera.Togglelight(0);
        LensLightChanged?.Invoke(camera);
    }

    private void SetSingleCameraLight(obj_machinery_camera selected)
    {
        if (selected != null && !Dm.truthy(selected.internal_light))
            selected = null;
        foreach (var old in Dm.each<obj_machinery_camera>(lit_cameras.Copy()))
        {
            if (old == selected)
                continue;
            ReleaseCameraLight(old);
        }
        if (selected != null && !Dm.@in(selected, lit_cameras))
        {
            selected.Togglelight(1);
            lit_cameras.Add(selected);
            LensLightChanged?.Invoke(selected);
        }
    }

    // Logout, death and deletion must also release any ordinary eye's claims before view_core.
    private void EndCameraSession()
    {
        camera_light_on = FALSE;
        if (_lens != null)
            StopLens(restore: false);
        else if (lit_cameras?.Count > 0)
            SetSingleCameraLight(null);
    }

    internal void StopLens(bool restore = true)
    {
        if (_lens == null)
            return;
        var session = _lens;
        var previous = _mount;
        _lens = null;
        _mount = null;
        _pan = _tilt = 0f;
        // A lens light ends with the lens. Resetting perspective must not light the whole area.
        camera_light_on = FALSE;
        SetSingleCameraLight(null);
        session.DisposeLens();
        if (previous != null)
            LensLightChanged?.Invoke(previous);
        if (!restore || !CanLook || client.eye != eyeobj)
            return;
        if (Dm.truthy(multicam_on))
            Waiting.NoSleep(reset_perspective(GLOB.ai_camera_room_landmark));
    }

    internal bool LensInput(datum_ai_lens session, string action, DmList data)
    {
        if (session != _lens || !LensValid || LensCamera is not { } camera || data == null
            || !Dm.eq(data["camera"], REF(camera)) || action is not ("look" or "step"))
            return false;
        float pan = Dm.num(data["yaw"]), tilt = Dm.num(data["pitch"]);
        if (!float.IsFinite(pan) || !float.IsFinite(tilt))
            return false;
        _pan = Math.Clamp(pan, -35f, 35f) * (MathF.PI / 180f);
        _tilt = Math.Clamp(tilt, -15f, 15f) * (MathF.PI / 180f);
        if (action == "step" && world.time > _lastStep)
        {
            _lastStep = world.time;
            float angle = Dm.str(data["direction"]) switch
            {
                "forward" => 0f, "back" => MathF.PI, "right" => -MathF.PI / 2, "left" => MathF.PI / 2,
                _ => float.NaN,
            };
            if (float.IsFinite(angle))
            {
                if (NextLens(camera, LensYaw + angle) is { } next && SelectLens(next))
                {
                    to_chat(this, span_notice(I18n.T(Tx.camera_view, html_encode(Dm.str(next.c_tag)))));
                    return true;
                }
                to_chat(this, span_notice(I18n.T(Tx.no_available_camera_in_that_direction)));
            }
        }
        LensLightChanged?.Invoke(camera);
        return false;
    }

    private obj_machinery_camera NextLens(obj_machinery_camera from, float yaw)
    {
        float right = MathF.Cos(yaw), north = MathF.Sin(yaw);
        var list = SScameras.get_available_camera_by_tag_list(network);
        obj_machinery_camera best = null;
        float distance = float.PositiveInfinity;
        foreach (object tag in Dm.each(list))
        {
            // DEVIATION(DV1731): a camera on another level of the same multi-z stack is a neighbour too (a tall room's upper half)
            if (list[tag] is not obj_machinery_camera target || !Dm.@in(OpenSpace.Deck(target.z), SSmapping.get_connected_levels(get_turf(from))) || target == from)
                continue;
            float x = target.x - from.x, y = target.y - from.y;
            float squared = x * x + y * y;
            // Nearest in a 90-degree sector. Equal distances retain the camera list's tag order.
            if (squared <= 0 || squared >= distance || -north * x + right * y < MathF.Abs(right * x + north * y) - 0.0001f
                || !SScameras.LensAvailable(target, network))
                continue;
            best = target;
            distance = squared;
        }
        return best;
    }
}

[DmPath("/datum/ai_lens")]
public partial class datum_ai_lens : datum
{
    internal mob_living_silicon_ai Owner;
    private datum_tgui _window;

    internal async DmTask<object> Open()
    {
        _window = Dm.@new<datum_tgui>(Owner, this, "AiLens", "Camera-only view");
        return await _window.open();
    }

    internal void Refresh()
    {
        if (_window != null)
            Waiting.NoSleep(_window.send_update());
    }

    internal void DisposeLens()
    {
        Owner = null;
        _window?.close();
        qdel(this);
    }

    public override object ui_state(mob user = null) => GLOB.always_state;

    public override async DmTask<object> ui_status(mob user = null, datum_ui_state state = null)
    {
        await DmTask.CompletedTask;
        return user != null && user == Owner && Owner.LensValid ? UI_INTERACTIVE : UI_CLOSE;
    }

    public override void ui_close(mob user = null) => Owner?.StopLens();

    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        if (ui != null && ui == _window)
        {
            if (user != Owner || Owner?.LensValid != true)
                ui.close();
            else
                await ui.send_update();
        }
        return null;
    }

    public override async DmTask<object> ui_data(mob user = null)
    {
        await DmTask.CompletedTask;
        var data = Dm.list();
        if (user == Owner && Owner?.LensValid == true && Owner.LensCamera is { } camera)
        {
            data["camera"] = REF(camera);
            // REF may return a mob tag. The private replica's EyeEntity is the world ID.
            data["eye"] = text_ref(Owner.eyeobj);
            data["x"] = camera.x;
            data["y"] = camera.y;
            data["z"] = camera.z;
            data["dir"] = camera.dir;
        }
        return data;
    }

    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        if (ui == null || ui != _window || ui.user != Owner || Owner == null || Dm.truthy(await base.ui_act(action, @params, ui, state)))
            return FALSE;
        return Owner.LensInput(this, Dm.str(action), @params) ? TRUE : FALSE;
    }
}
