namespace WebTimViecThongMinh.Models.Vnpay;

public static class PostingPackages
{
    public static int PostsFor(int amount) => amount switch
    {
        49000 => 5,
        99000 => 15,
        199000 => 35,
        _ => 0
    };
}
