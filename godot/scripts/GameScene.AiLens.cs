using System.Linq;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Godot;

namespace Anomaly.Client;

public partial class GameScene
{
    private AiLensView _lensView;
    private Vector3 _lensPosition;
    private (float Yaw, float Pitch) _beforeLens;
    private TguiContext LensContext => _tguiWindows?.AnyOpen == true
        ? _tguiWindows.Open.FirstOrDefault(w => w.Interface == AiLensView.Interface)?.Context : null;

    // DEVIATION(DV1113): use the normal AI eye and its static, never a second world or a client-picked turf.
    private bool UpdateLens(long own, bool cameraEye)
    {
        var replica = _feed.Replica;
        var data = LensContext?.Data;
        if (cameraEye && !EditorOn && AiLensView.Mounted(replica, own, data))
        {
            long camera = CameraViewPose.IdOfRef(data.Str("camera"));
            int x = (int)data.Num("x"), y = (int)data.Num("y"), z = (int)data.Num("z");
            _lensView ??= new AiLensView();
            if (_lensView.Camera == 0)
                _beforeLens = (_rig.Yaw, _rig.Pitch);
            var mount = CameraViewPose.AiLens(x, y, z, (byte)data.Num("dir"));
            _lensPosition = new Vector3(mount.X, mount.Y, mount.Z);
            _lensView.Look(camera, mount.Yaw, mount.Pitch, _rig.Yaw, _rig.Pitch);
            _rig.SetMode(CameraMode.FirstPerson);
            (_rig.Yaw, _rig.Pitch) = (_lensView.Yaw, _lensView.Pitch);
            return true;
        }
        if (_lensView != null)
        {
            if (_lensView.Camera != 0 && cameraEye)
            {
                _rig.SetMode(CameraMode.Orbit);
                (_rig.Yaw, _rig.Pitch) = _beforeLens;
            }
            // The UI and the new eye can arrive on different frames. Preserve the pressed-key
            // latch until release, even when a jump to another level has to wait for coverage.
            if (data == null)
                _lensView = null;
            else
                _lensView.Look(0, 0, 0, 0, 0);
        }
        return false;
    }

    private bool LensInputBlocked => KeyboardTaken || PanelsOpen || ChatTyping || DevMenuOpen || ActionsMenuOpen
        || _departmentMenu?.Visible == true || _stripMenu?.Visible == true || _storageWindow?.IsOpen == true
        || _things.IsOpen || _heldList || _radialModel.Phase != RadialPhase.Closed || _emoteWheel.IsOpen
        || AiLensView.PromptOpen(_tguiWindows) || !GetWindow().HasFocus();

    private MoveKeys LensMovement(MoveKeys keys, bool blocked, double now)
    {
        var context = LensContext;
        if (context == null)
            return keys;
        _lensView ??= new AiLensView();
        string camera = context.Data.Str("camera");
        if (_lensView.Camera != 0 && CameraViewPose.IdOfRef(camera) == _lensView.Camera
            && AiLensView.Mounted(_feed.Replica, _feed.OwnEntity, context.Data))
        {
            // Apply captured mouse motion before resolving a key pressed in the same frame.
            var mount = CameraViewPose.Of(0, 0, 0, (byte)context.Data.Num("dir"));
            _lensView.Look(_lensView.Camera, mount.Yaw, mount.Pitch, _rig.Yaw, _rig.Pitch);
            // Sample through UI focus to latch keys already down when a prompt closes.
            _lensView.Dispatch(context, blocked ? ReadMoveKeys() : keys, blocked || LensInputBlocked, now);
        }
        else
            _lensView.Input(blocked ? ReadMoveKeys() : keys, true, now);
        return MoveKeys.None;
    }
}
