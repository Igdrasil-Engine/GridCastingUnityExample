using GridCasting.Executor;
using UnityEngine;

namespace Commands
{
    public class Fireball : ICommand
    {
        public void Execute(CommandContext context)
        {
            Debug.Log("Fireball");
        }
    }
}