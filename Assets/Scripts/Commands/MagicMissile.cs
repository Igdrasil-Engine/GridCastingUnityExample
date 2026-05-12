using GridCasting.Executor;
using UnityEngine;

namespace Commands
{
    public class MagicMissile : ICommand
    {
        public void Execute(CommandContext context)
        {
            Debug.Log("Magic Missile");
        }
    }
}