namespace W6
{
using System;
using System.Collections.Generic;

namespace Functions.Auto
{
    public static class BossTracker
    {
        // mobId -> spawn timestamp (UTC seconds)
        private static readonly Dictionary<int, long> spawnTimes = new Dictionary<int, long>();

        /// <summary>
        /// Record the spawn time of a mob (boss) identified by its mobId.
        /// </summary>
        public static void RecordSpawn(int mobId)
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            lock (spawnTimes)
            {
                spawnTimes[mobId] = now;
            }
        }

        /// <summary>
        /// Send the recorded spawn time to the server using the custom message ID.
        /// </summary>
        public static void SendSpawnToServer(int mobId)
        {
            long timestamp;
            lock (spawnTimes)
            {
                if (!spawnTimes.TryGetValue(mobId, out timestamp))
                    return; // no record, nothing to send
            }
            // Build a message: first byte is the custom command ID
            Message msg = new Message(Constants.ID_BOSS_SPAWN);
            msg.writer().writeInt(mobId);
            msg.writer().writeLong(timestamp);
            // Use the existing Service singleton to transmit
            Service.gI().sendMessage(msg);
        }

        /// <summary>
        /// Convenience: record and immediately send.
        /// </summary>
        public static void RecordAndSend(int mobId)
        {
            RecordSpawn(mobId);
            SendSpawnToServer(mobId);
        }
    }
}

}