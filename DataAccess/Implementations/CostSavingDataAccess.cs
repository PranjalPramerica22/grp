using System.Data;
using Microsoft.Data.SqlClient;
using TaskTracker.DataAccess.Contracts;
using TaskTracker.Models.Entities;

namespace TaskTracker.DataAccess.Implementations;

public class CostSavingDataAccess : ICostSavingDataAccess
{
    private readonly SqlConnectionFactory _connectionFactory;

    public CostSavingDataAccess(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task Insert(CostSaving model, string createdBy)
    {
        using var conn = _connectionFactory.CreateConnection();
        using var cmd = new SqlCommand("usp_Insert_CostSaving", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@ProjectName", model.ProjectName);
        cmd.Parameters.AddWithValue("@Description", (object?)model.Description ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Remarks", (object?)model.Remarks ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@YearOfSaving", model.YearOfSaving);
        cmd.Parameters.AddWithValue("@AmountOfSaving", model.AmountOfSaving);
        cmd.Parameters.AddWithValue("@SavingType", model.SavingType);
        cmd.Parameters.AddWithValue("@Recurrence", (object?)model.Recurrence ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Frequency", (object?)model.Frequency ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@DateOfRealisation", (object?)model.DateOfRealisation ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ProposedDate", (object?)model.ProposedDate ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ProposedProjectDetails", (object?)model.ProposedProjectDetails ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Period", (object?)model.Period ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@DepartmentId", (object?)model.DepartmentId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@SubDepartmentId", (object?)model.SubDepartmentId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@SavedByLanID", (object?)model.SavedByLanID ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CreatedBy", createdBy);
        cmd.Parameters.AddWithValue("@SavingStartsFrom", (object?)model.SavingStartsFrom ?? DBNull.Value);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task Update(CostSaving model, string updatedBy)
    {
        using var conn = _connectionFactory.CreateConnection();
        using var cmd = new SqlCommand("usp_Update_CostSaving", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@CostSavingId", model.CostSavingId);
        cmd.Parameters.AddWithValue("@ProjectName", model.ProjectName);
        cmd.Parameters.AddWithValue("@Description", (object?)model.Description ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Remarks", (object?)model.Remarks ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@YearOfSaving", model.YearOfSaving);
        cmd.Parameters.AddWithValue("@AmountOfSaving", model.AmountOfSaving);
        cmd.Parameters.AddWithValue("@SavingType", model.SavingType);
        cmd.Parameters.AddWithValue("@Recurrence", (object?)model.Recurrence ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Frequency", (object?)model.Frequency ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@DateOfRealisation", (object?)model.DateOfRealisation ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ProposedDate", (object?)model.ProposedDate ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ProposedProjectDetails", (object?)model.ProposedProjectDetails ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Period", (object?)model.Period ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@DepartmentId", (object?)model.DepartmentId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@SubDepartmentId", (object?)model.SubDepartmentId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@SavedByLanID", (object?)model.SavedByLanID ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@UpdatedBy", updatedBy);
        cmd.Parameters.AddWithValue("@SavingStartsFrom", (object?)model.SavingStartsFrom ?? DBNull.Value);
        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<CostSaving>> GetMySavings(string lanId)
    {
        return await FetchList("usp_Get_MyCostSavings", new SqlParameter("@LanID", lanId));
    }

    public async Task<List<CostSaving>> GetAllSavings()
    {
        return await FetchList("usp_Get_AllCostSavings");
    }

    public async Task<CostSaving?> GetById(int id)
    {
        using var conn = _connectionFactory.CreateConnection();
        using var cmd = new SqlCommand("usp_Get_CostSavingById", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@CostSavingId", id);
        await conn.OpenAsync();
        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
            return Map(reader);
        return null;
    }

    public async Task<List<(int Id, string Name)>> GetDepartments()
    {
        var list = new List<(int, string)>();
        using var conn = _connectionFactory.CreateConnection();
        using var cmd = new SqlCommand("usp_Get_Departments", conn) { CommandType = CommandType.StoredProcedure };
        await conn.OpenAsync();
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            list.Add((reader.GetInt32(0), reader.GetString(1)));
        return list;
    }

    public async Task<List<(int Id, string Name)>> GetSubDepartments(int departmentId)
    {
        var list = new List<(int, string)>();
        using var conn = _connectionFactory.CreateConnection();
        using var cmd = new SqlCommand("usp_Get_SubDepartments", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@DepartmentId", departmentId);
        await conn.OpenAsync();
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            list.Add((reader.GetInt32(0), reader.GetString(1)));
        return list;
    }

    private async Task<List<CostSaving>> FetchList(string spName, SqlParameter? param = null)
    {
        var list = new List<CostSaving>();
        using var conn = _connectionFactory.CreateConnection();
        using var cmd = new SqlCommand(spName, conn) { CommandType = CommandType.StoredProcedure };
        if (param != null) cmd.Parameters.Add(param);
        await conn.OpenAsync();
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            list.Add(Map(reader));
        return list;
    }

    private static CostSaving Map(System.Data.Common.DbDataReader r)
    {
        return new CostSaving
        {
            CostSavingId = r.GetInt32(r.GetOrdinal("CostSavingId")),
            ProjectName = r.GetString(r.GetOrdinal("ProjectName")),
            Description = r.IsDBNull(r.GetOrdinal("Description")) ? null : r.GetString(r.GetOrdinal("Description")),
            Remarks = r.IsDBNull(r.GetOrdinal("Remarks")) ? null : r.GetString(r.GetOrdinal("Remarks")),
            YearOfSaving = r.GetInt32(r.GetOrdinal("YearOfSaving")),
            SavingStartsFrom = r.IsDBNull(r.GetOrdinal("SavingStartsFrom")) ? null : r.GetDateTime(r.GetOrdinal("SavingStartsFrom")),
            AmountOfSaving = r.GetDecimal(r.GetOrdinal("AmountOfSaving")),
            SavingType = r.IsDBNull(r.GetOrdinal("SavingType")) ? "OneTime" : r.GetString(r.GetOrdinal("SavingType")),
            Recurrence = r.IsDBNull(r.GetOrdinal("Recurrence")) ? null : r.GetString(r.GetOrdinal("Recurrence")),
            Frequency = r.IsDBNull(r.GetOrdinal("Frequency")) ? null : r.GetString(r.GetOrdinal("Frequency")),
            DateOfRealisation = r.IsDBNull(r.GetOrdinal("DateOfRealisation")) ? null : r.GetDateTime(r.GetOrdinal("DateOfRealisation")),
            ProposedDate = r.IsDBNull(r.GetOrdinal("ProposedDate")) ? null : r.GetDateTime(r.GetOrdinal("ProposedDate")),
            ProposedProjectDetails = r.IsDBNull(r.GetOrdinal("ProposedProjectDetails")) ? null : r.GetString(r.GetOrdinal("ProposedProjectDetails")),
            Period = r.IsDBNull(r.GetOrdinal("Period")) ? null : r.GetString(r.GetOrdinal("Period")),
            DepartmentId = r.IsDBNull(r.GetOrdinal("DepartmentId")) ? null : r.GetInt32(r.GetOrdinal("DepartmentId")),
            DepartmentName = r.IsDBNull(r.GetOrdinal("DepartmentName")) ? null : r.GetString(r.GetOrdinal("DepartmentName")),
            SubDepartmentId = r.IsDBNull(r.GetOrdinal("SubDepartmentId")) ? null : r.GetInt32(r.GetOrdinal("SubDepartmentId")),
            SubDepartmentName = r.IsDBNull(r.GetOrdinal("SubDepartmentName")) ? null : r.GetString(r.GetOrdinal("SubDepartmentName")),
            SavedByLanID = r.IsDBNull(r.GetOrdinal("SavedByLanID")) ? null : r.GetString(r.GetOrdinal("SavedByLanID")),
            SavedByName = r.IsDBNull(r.GetOrdinal("SavedByName")) ? null : r.GetString(r.GetOrdinal("SavedByName")),
            CreatedBy = r.GetString(r.GetOrdinal("CreatedBy")),
            CreatedByName = r.IsDBNull(r.GetOrdinal("CreatedByName")) ? null : r.GetString(r.GetOrdinal("CreatedByName")),
            CreatedOn = r.GetDateTime(r.GetOrdinal("CreatedOn")),
            UpdatedBy = r.IsDBNull(r.GetOrdinal("UpdatedBy")) ? null : r.GetString(r.GetOrdinal("UpdatedBy")),
            UpdatedOn = r.IsDBNull(r.GetOrdinal("UpdatedOn")) ? null : r.GetDateTime(r.GetOrdinal("UpdatedOn")),
            IsActive = r.GetBoolean(r.GetOrdinal("IsActive"))
        };
    }
}
