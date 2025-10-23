namespace HumHum.Backend.DataModels
{
    public enum OrderStatus
    {
        UnConfirmed,
        Confirmed,
        AcceptedByCaptain,
        CaptainPickedUp,
        CaptainDroppedOff,
        CanceledByClient,
        CanceledByCaptain,
        NoCaptainsFound
    }
}
