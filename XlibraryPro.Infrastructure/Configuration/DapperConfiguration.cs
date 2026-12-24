using System.Data;
using Dapper;

namespace XlibraryPro.Infrastructure.Configuration;

public static class DapperConfiguration
{
    public static void Apply()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
        SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());
    }

    private sealed class DateOnlyTypeHandler : SqlMapper.TypeHandler<DateOnly>
    {
        public override void SetValue(IDbDataParameter parameter, DateOnly value) => parameter.Value = value;

        public override DateOnly Parse(object value) => value switch
        {
            DateOnly date     => date,
            DateTime dateTime => DateOnly.FromDateTime(dateTime),
            _                 => throw new InvalidCastException($"Cannot read {value.GetType().Name} as a date.")
        };
    }
}
