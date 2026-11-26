using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace vMenu2.Client.Core
{
    /// <summary>
    /// Core utility class for handling vehicle spawning mechanics safely.
    /// </summary>
    public static class VehicleSpawner
    {
        /// <summary>
        /// Spawns a vehicle based on the provided model name and user preferences.
        /// Includes safe-distance calculations to prevent entity clipping when not replacing the current vehicle.
        /// </summary>
        /// <param name="model">The spawn name of the vehicle (e.g., "sultan").</param>
        /// <param name="spawnInside">If true, teleports the player into the driver's seat upon creation.</param>
        /// <param name="replacePrevious">If true, deletes the player's current vehicle and spawns the new one in its exact location.</param>
        public static async Task SpawnVehicle(string model, bool spawnInside, bool replacePrevious)
        {
            uint hash = (uint)GetHashKey(model);

            // Double-check if the model exists and is actually a vehicle before proceeding
            if (!IsModelInCdimage(hash) || !IsModelAVehicle(hash))
            {
                Debug.WriteLine($"[vMenu2] Cannot spawn {model}: Model is not in CD image or is not a vehicle.");
                return;
            }

            // Request the model and yield execution until the game engine loads it into memory.
            RequestModel(hash);
            while (!HasModelLoaded(hash))
            {
                await BaseScript.Delay(0);
            }

            var playerPed = Game.PlayerPed;
            Vehicle currentVehicle = playerPed.CurrentVehicle;

            Vector3 pos = playerPed.Position;
            float heading = playerPed.Heading;

            // Verify if the player is actually the driver of their current vehicle.
            // This prevents replacing a vehicle if the player is merely a passenger.
            bool isDriver = currentVehicle != null &&
                            currentVehicle.Exists() &&
                            currentVehicle.GetPedOnSeat(VehicleSeat.Driver) == playerPed;

            if (replacePrevious && isDriver)
            {
                // Inherit the exact position and rotation of the vehicle we are replacing
                pos = currentVehicle.Position;
                heading = currentVehicle.Heading;

                // Remove the old vehicle from the world
                currentVehicle.Delete();
            }
            else if (currentVehicle != null && currentVehicle.Exists())
            {
                // If the player is in a vehicle but not replacing it (or is a passenger),
                // calculate dimensions to spawn the new vehicle safely to the side.
                currentVehicle.Model.GetDimensions(out Vector3 curMin, out Vector3 curMax);
                float currentWidth = curMax.X - curMin.X;

                Model newModel = new Model((int)hash);
                newModel.GetDimensions(out Vector3 newMin, out Vector3 newMax);
                float newWidth = newMax.X - newMin.X;

                // Calculate safe distance: half of current width + half of new width + 1.0m buffer
                float safeOffsetX = (currentWidth / 2f) + (newWidth / 2f) + 1.0f;

                // Offset position to the right of the current vehicle
                pos = currentVehicle.GetOffsetPosition(new Vector3(safeOffsetX, 0f, 0f));
                heading = currentVehicle.Heading;
            }
            else if (!spawnInside)
            {
                // If the player is on foot and doesn't want to spawn inside,
                // spawn the vehicle 3 meters in front of them to avoid dropping it on their head.
                pos = playerPed.GetOffsetPosition(new Vector3(0f, 3.0f, 0f));
            }

            // Create the vehicle entity via the CitizenFX wrapper API
            Vehicle vehicle = await World.CreateVehicle(new Model((int)hash), pos, heading);

            // Move the player into the driver's seat if requested
            if (spawnInside)
            {
                playerPed.SetIntoVehicle(vehicle, VehicleSeat.Driver);
            }

            // Free the model from memory so the game engine can unload it when it's no longer used.
            SetModelAsNoLongerNeeded(hash);
        }
    }
}