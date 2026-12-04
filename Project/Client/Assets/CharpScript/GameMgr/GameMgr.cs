public class GameMgr : BaseInstance<GameMgr>
{
    public readonly DataMgr dataMgr = new DataMgr();

    public static void StartRun(Player player, IPlayerMovementPath track, FollowCamera camera, GameUI gameUI,
        int maxPhones, int minTargetMeters, int maxTargetMeters)
    {
        player.Init(track);
        camera.Init(player.transform);
        GameState.Instance.StartRun(player, maxPhones, minTargetMeters, maxTargetMeters);
        CampusArchitecture.Interface.SendCommand<UnityEngine.GameObject>(new OpenUICommand(gameUI.gameObject));
    }
}
