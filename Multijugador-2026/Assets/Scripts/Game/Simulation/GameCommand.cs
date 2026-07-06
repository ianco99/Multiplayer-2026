using System;

namespace Game.Simulation
{
    public struct GameCommand
    {
        public CommandType Type;
        public int ActorUnitId;
        public int TargetX;
        public int TargetY;

        public byte[] Serialize()
        {
            byte[] bytes = new byte[13];
            bytes[0] = (byte)Type;
            Buffer.BlockCopy(BitConverter.GetBytes(ActorUnitId), 0, bytes, 1, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(TargetX), 0, bytes, 5, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(TargetY), 0, bytes, 9, 4);
            return bytes;
        }

        public static GameCommand Deserialize(byte[] bytes)
        {
            GameCommand command = new GameCommand();
            command.Type = (CommandType)bytes[0];
            command.ActorUnitId = BitConverter.ToInt32(bytes, 1);
            command.TargetX = BitConverter.ToInt32(bytes, 5);
            command.TargetY = BitConverter.ToInt32(bytes, 9);
            return command;
        }

        public static GameCommand MoveCommand(int actorUnitId, int targetX, int targetY)
        {
            GameCommand command = new GameCommand();
            command.Type = CommandType.Move;
            command.ActorUnitId = actorUnitId;
            command.TargetX = targetX;
            command.TargetY = targetY;
            return command;
        }

        public static GameCommand CreateCommand(int actorUnitId, int targetX, int targetY)
        {
            GameCommand command = new GameCommand();
            command.Type = CommandType.Create;
            command.ActorUnitId = actorUnitId;
            command.TargetX = targetX;
            command.TargetY = targetY;
            return command;
        }

        public static GameCommand AttackCommand(int actorUnitId, int targetX, int targetY)
        {
            GameCommand command = new GameCommand();
            command.Type = CommandType.Attack;
            command.ActorUnitId = actorUnitId;
            command.TargetX = targetX;
            command.TargetY = targetY;
            return command;
        }

        public static GameCommand EndTurnCommand()
        {
            GameCommand command = new GameCommand();
            command.Type = CommandType.EndTurn;
            return command;
        }
    }
}
