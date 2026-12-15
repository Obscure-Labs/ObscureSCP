using CommandSystem;
using CommandSystem.Commands.RemoteAdmin.Dummies;
using Exiled.API.Features;
using GameCore;
using ObscureLabs.API.Features;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MEC;

namespace ObscureLabs.Commands.Admins
{
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public class DummyCom : ICommand
    {
        public string Command => "PlayAudio";

        public string[] Aliases => new string[] { "dumb" };

        public string Description => "aaaa";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (arguments.Count == 0)
            {
                response =
                    "Usage: fleeb";
                return true;
            }

            Timing.RunCoroutine(SpeakerThing.PlaySound(Player.Get(sender), arguments.At(0)));

            response = "skreeb";
            return false;
        }
    }
}
