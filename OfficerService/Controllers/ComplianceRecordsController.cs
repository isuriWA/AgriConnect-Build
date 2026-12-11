using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OfficerService.DTOs;
using OfficerService.Entities;
using OfficerService.Extensions;
using OfficerService.IServices;

namespace OfficerService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("Compliance Monitoring")]
[Authorize]
public class ComplianceRecordsController : ControllerBase
{
    private readonly IComplianceRecordService _records;

    public ComplianceRecordsController(IComplianceRecordService records)
    {
        _records = records;
    }

    ///List inspection records
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ComplianceRecordResponseDto>>> GetAll(
        [FromQuery] bool mine, [FromQuery] ComplianceSubjectType? subjectType,
        [FromQuery] int? subjectId, [FromQuery] ComplianceStatus? status, [FromQuery] bool? reviewDue)
    {
        int? officerId = mine ? User.GetOfficerId() : null;
        return Ok(await _records.GetAllAsync(officerId, subjectType, subjectId, status, reviewDue));
    }

    ///Get one inspection record by id
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ComplianceRecordResponseDto>> GetById(int id) =>
        Ok(await _records.GetByIdAsync(id));

    ///Record an inspection 
    [HttpPost]
    public async Task<ActionResult<ComplianceRecordResponseDto>> Create(CreateComplianceRecordDto dto)
    {
        var created = await _records.CreateAsync(User.GetOfficerId(), dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    ///Re-inspect updates
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ComplianceRecordResponseDto>> Update(int id, UpdateComplianceRecordDto dto) =>
        Ok(await _records.UpdateAsync(id, User.GetOfficerId(), dto));
}
