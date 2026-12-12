namespace RoomBooking.Domain.Enums;

public enum RoomKind
{
    Desk = 1,
    MeetingRoom = 2,
    ConferenceHall = 3,
    Studio = 4
}

public enum BookingStatus
{
    Pending = 1,
    Confirmed = 2,
    Cancelled = 3
}
