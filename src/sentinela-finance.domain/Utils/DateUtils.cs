namespace Sentinela.Finance.Domain.Utils;

public static class DateUtils
{
    public static DateOnly Hoje() => DateOnly.FromDateTime(DateTime.Today);

    public static DateOnly DiasUteisAFrente(int dias)
    {
        var data = Hoje();
        int adicionados = 0;
        while (adicionados < dias)
        {
            data = data.AddDays(1);
            if (data.DayOfWeek != DayOfWeek.Saturday &&
                data.DayOfWeek != DayOfWeek.Sunday)
                adicionados++;
        }
        return data;
    }

    public static bool VenceEm(DateOnly vencimento, int dias)
        => vencimento >= Hoje() && vencimento <= Hoje().AddDays(dias);

    public static string FormatarParaPainel(DateTime dt)
        => dt.ToString("dd/MM/yyyy HH:mm");
}
