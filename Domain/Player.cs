using System;
using System.Collections.Generic;
using System.Text;

namespace Domain
{
    public class Player
    {

        public int Id { get; set; }
        public string? DeviceId {  get; set; }
        public string? Name { get; set; }
        public PlayerState State { get; set; } = PlayerState.Waiting;
    }
}
