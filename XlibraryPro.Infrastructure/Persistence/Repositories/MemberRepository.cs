using System.Data;
using Dapper;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Members;
using XlibraryPro.Infrastructure.Configuration;

namespace XlibraryPro.Infrastructure.Persistence.Repositories;

public class MemberRepository(IConnectionFactory db) : IMemberRepository
{
    public async Task<IEnumerable<MemberModel>> GetAllAsync(CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        return await conn.QueryAsync<MemberModel>(
            new CommandDefinition("SELECT * FROM fn_get_all_members()", cancellationToken: ct));
    }

    public async Task<MemberDetailModel?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<MemberDetailModel>(
            new CommandDefinition("SELECT * FROM fn_get_member(@p_entrance_id)", new { p_entrance_id = id }, cancellationToken: ct));
    }

    public async Task<IEnumerable<MemberModel>> SearchAsync(string term, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        return await conn.QueryAsync<MemberModel>(
            new CommandDefinition("SELECT * FROM fn_search_members(@p_term)", new { p_term = term }, cancellationToken: ct));
    }

    public async Task<MemberActionOutcome> ActionAsync(long id, MemberWriteModel member, string vAction, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        var p = new DynamicParameters();
        p.Add("v_out",              0,  DbType.Int32, ParameterDirection.InputOutput);
        p.Add("p_id",               id, DbType.Int64, ParameterDirection.InputOutput);
        p.Add("p_first_name",       member.FirstName);
        p.Add("p_middle_name",      member.MiddleName);
        p.Add("p_last_name",        member.LastName);
        p.Add("p_date_of_birth",    member.DateOfBirth);
        p.Add("p_gender",           member.Gender);
        p.Add("p_email",            member.Email);
        p.Add("p_address",          member.Address);
        p.Add("p_phone_primary",    member.PhonePrimary);
        p.Add("p_phone_secondary",  member.PhoneSecondary);
        p.Add("p_member_status_id", member.MemberStatusId);
        p.Add("p_student_batch_id", member.StudentBatchId);
        p.Add("p_membership_date",  member.MembershipDate);
        p.Add("p_membership_fee",   member.MembershipFee);
        p.Add("p_notes",            member.Notes);
        p.Add("p_action",           vAction);
        await conn.ExecuteAsync(new CommandDefinition(
            "sp_action_member", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        return new MemberActionOutcome(p.Get<int>("v_out"), p.Get<long?>("p_id") ?? 0);
    }
}
