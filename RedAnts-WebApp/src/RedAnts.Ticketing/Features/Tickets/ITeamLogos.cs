namespace RedAnts.Ticketing.Features.Tickets;

public interface ITeamLogos
{
    byte[]? ClubLogo();

    byte[]? FromMedia(string? url);
}
