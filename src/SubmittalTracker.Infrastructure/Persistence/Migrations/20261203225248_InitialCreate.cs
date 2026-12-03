using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SubmittalTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Files",
                columns: table => new
                {
                    FileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StoragePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    FileDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Files", x => x.FileId);
                });

            migrationBuilder.CreateTable(
                name: "ResponsibleCompanies",
                columns: table => new
                {
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ContactName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ContactPhone = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ContactEmail = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResponsibleCompanies", x => x.CompanyId);
                    table.CheckConstraint("CK_ResponsibleCompanies_Status", "[Status] IN ('Active','Archived')");
                    table.CheckConstraint("CK_ResponsibleCompanies_Type", "[Type] IN ('GeneralContractor','Subcontractor','Supplier','Consultant','Other')");
                });

            migrationBuilder.CreateTable(
                name: "SpecSections",
                columns: table => new
                {
                    SpecSectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpecSections", x => x.SpecSectionId);
                    table.CheckConstraint("CK_SpecSections_CodeFormat", "[Code] LIKE '[0-9][0-9] [0-9][0-9] [0-9][0-9]'");
                    table.CheckConstraint("CK_SpecSections_Status", "[Status] IN ('Active','Archived')");
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DeactivatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.UserId);
                    table.CheckConstraint("CK_Users_DeactivatedAt", "([Status] = 'Active' AND [DeactivatedAt] IS NULL) OR ([Status] = 'Deactivated' AND [DeactivatedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_Users_Role", "[Role] IN ('Submitter','ProjectManager','TechnicalReviewer','SystemAdministrator')");
                    table.CheckConstraint("CK_Users_Status", "[Status] IN ('Active','Deactivated')");
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Projects",
                columns: table => new
                {
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DefaultReviewPeriodDays = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Projects", x => x.ProjectId);
                    table.CheckConstraint("CK_Projects_DefaultReviewPeriodDays", "[DefaultReviewPeriodDays] >= 1");
                    table.CheckConstraint("CK_Projects_Number_NotEmpty", "LEN(TRIM([Number])) > 0");
                    table.CheckConstraint("CK_Projects_Status", "[Status] IN ('Active','Archived')");
                    table.ForeignKey(
                        name: "FK_Projects_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "ProjectMemberships",
                columns: table => new
                {
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AddedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    AddedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectMemberships", x => new { x.ProjectId, x.UserId });
                    table.ForeignKey(
                        name: "FK_ProjectMemberships_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "ProjectId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjectMemberships_Users_AddedByUserId",
                        column: x => x.AddedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_ProjectMemberships_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "ProjectSpecSections",
                columns: table => new
                {
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SpecSectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SelectedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    SelectedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectSpecSections", x => new { x.ProjectId, x.SpecSectionId });
                    table.ForeignKey(
                        name: "FK_ProjectSpecSections_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "ProjectId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjectSpecSections_SpecSections_SpecSectionId",
                        column: x => x.SpecSectionId,
                        principalTable: "SpecSections",
                        principalColumn: "SpecSectionId");
                    table.ForeignKey(
                        name: "FK_ProjectSpecSections_Users_SelectedByUserId",
                        column: x => x.SelectedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "Acknowledgements",
                columns: table => new
                {
                    AcknowledgementId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RevisionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcknowledgedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcknowledgedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    Comments = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Acknowledgements", x => x.AcknowledgementId);
                    table.ForeignKey(
                        name: "FK_Acknowledgements_Users_AcknowledgedByUserId",
                        column: x => x.AcknowledgedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "ReturnByOverrides",
                columns: table => new
                {
                    OverrideId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RevisionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PriorReturnByDate = table.Column<DateOnly>(type: "date", nullable: true),
                    NewReturnByDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OverriddenByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OverriddenAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReturnByOverrides", x => x.OverrideId);
                    table.CheckConstraint("CK_ReturnByOverrides_PriorVsNew", "[PriorReturnByDate] IS NULL OR [NewReturnByDate] <> [PriorReturnByDate]");
                    table.ForeignKey(
                        name: "FK_ReturnByOverrides_Users_OverriddenByUserId",
                        column: x => x.OverriddenByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "ReviewReassignments",
                columns: table => new
                {
                    ReassignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PriorReviewerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NewReviewerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReassignedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReassignedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewReassignments", x => x.ReassignmentId);
                    table.CheckConstraint("CK_ReviewReassignments_PriorVsNew", "[PriorReviewerUserId] <> [NewReviewerUserId]");
                    table.ForeignKey(
                        name: "FK_ReviewReassignments_Users_NewReviewerUserId",
                        column: x => x.NewReviewerUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_ReviewReassignments_Users_PriorReviewerUserId",
                        column: x => x.PriorReviewerUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_ReviewReassignments_Users_ReassignedByUserId",
                        column: x => x.ReassignedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "Reviews",
                columns: table => new
                {
                    ReviewId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReviewerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    Decision = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Comments = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: true),
                    RevisionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reviews", x => x.ReviewId);
                    table.CheckConstraint("CK_Reviews_Comments", "([Decision] IN ('ReviseAndResubmit','Rejected') AND [Comments] IS NOT NULL AND LEN(TRIM([Comments])) > 0) OR ([Decision] NOT IN ('ReviseAndResubmit','Rejected') OR [Decision] IS NULL)");
                    table.CheckConstraint("CK_Reviews_DecidedAt", "([Decision] IS NULL AND [DecidedAt] IS NULL) OR ([Decision] IS NOT NULL AND [DecidedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_Reviews_Decision", "[Decision] IS NULL OR [Decision] IN ('Approved','ApprovedAsNoted','ReviseAndResubmit','Rejected')");
                    table.ForeignKey(
                        name: "FK_Reviews_Users_AssignedByUserId",
                        column: x => x.AssignedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_Reviews_Users_ReviewerUserId",
                        column: x => x.ReviewerUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "Revisions",
                columns: table => new
                {
                    RevisionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmittalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RevisionNumber = table.Column<int>(type: "int", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: true),
                    SubmittedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReturnByDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PlannedReturnByDate = table.Column<DateOnly>(type: "date", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Revisions", x => x.RevisionId);
                    table.CheckConstraint("CK_Revisions_PlannedReturnByDate", "[PlannedReturnByDate] IS NULL OR [SubmittedAt] IS NULL");
                    table.CheckConstraint("CK_Revisions_ReturnByDate", "[ReturnByDate] IS NULL OR [SubmittedAt] IS NULL OR [ReturnByDate] >= CAST([SubmittedAt] AS DATE)");
                    table.CheckConstraint("CK_Revisions_RevisionNumber", "[RevisionNumber] >= 1");
                    table.CheckConstraint("CK_Revisions_SubmissionConsistency", "([SubmittedAt] IS NULL AND [SubmittedByUserId] IS NULL) OR ([SubmittedAt] IS NOT NULL AND [SubmittedByUserId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_Revisions_Users_SubmittedByUserId",
                        column: x => x.SubmittedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "SubmittalDocuments",
                columns: table => new
                {
                    DocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RevisionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UploadedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    UploadedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubmittalDocuments", x => x.DocumentId);
                    table.ForeignKey(
                        name: "FK_SubmittalDocuments_Revisions_RevisionId",
                        column: x => x.RevisionId,
                        principalTable: "Revisions",
                        principalColumn: "RevisionId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SubmittalDocuments_Users_UploadedByUserId",
                        column: x => x.UploadedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "Submittals",
                columns: table => new
                {
                    SubmittalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SpecSectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ResponsibleCompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NumberSpecSectionCode = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    NumberSequence = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CurrentRevisionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ClosedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Submittals", x => x.SubmittalId);
                    table.CheckConstraint("CK_Submittals_ClosedAt", "([Status] IN ('Approved','Closed','Rejected','Withdrawn','Abandoned') AND [ClosedAt] IS NOT NULL) OR ([Status] NOT IN ('Approved','Closed','Rejected','Withdrawn','Abandoned') AND [ClosedAt] IS NULL)");
                    table.CheckConstraint("CK_Submittals_NumberSequence", "[NumberSequence] >= 1");
                    table.CheckConstraint("CK_Submittals_NumberSpecSectionCode", "[NumberSpecSectionCode] LIKE '[0-9][0-9] [0-9][0-9] [0-9][0-9]'");
                    table.CheckConstraint("CK_Submittals_Status", "[Status] IN ('Draft','Submitted','UnderReview','Approved','AwaitingAcknowledgement','Closed','RevisionRequired','Rejected','Withdrawn','Abandoned')");
                    table.CheckConstraint("CK_Submittals_Type", "[Type] IN ('ShopDrawing','ProductData','Sample','Mockup','OAndM','Warranty','Certification')");
                    table.ForeignKey(
                        name: "FK_Submittals_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "ProjectId");
                    table.ForeignKey(
                        name: "FK_Submittals_ResponsibleCompanies_ResponsibleCompanyId",
                        column: x => x.ResponsibleCompanyId,
                        principalTable: "ResponsibleCompanies",
                        principalColumn: "CompanyId");
                    table.ForeignKey(
                        name: "FK_Submittals_Revisions_CurrentRevisionId",
                        column: x => x.CurrentRevisionId,
                        principalTable: "Revisions",
                        principalColumn: "RevisionId");
                    table.ForeignKey(
                        name: "FK_Submittals_SpecSections_SpecSectionId",
                        column: x => x.SpecSectionId,
                        principalTable: "SpecSections",
                        principalColumn: "SpecSectionId");
                    table.ForeignKey(
                        name: "FK_Submittals_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "StatusTransitions",
                columns: table => new
                {
                    TransitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmittalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RevisionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FromStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ToStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ChangedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChangedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StatusTransitions", x => x.TransitionId);
                    table.CheckConstraint("CK_StatusTransitions_FromToDiffer", "[FromStatus] <> [ToStatus]");
                    table.CheckConstraint("CK_StatusTransitions_ReasonForTermination", "([ToStatus] IN ('Withdrawn','Abandoned') AND [Reason] IS NOT NULL AND LEN(TRIM([Reason])) > 0) OR ([ToStatus] NOT IN ('Withdrawn','Abandoned'))");
                    table.ForeignKey(
                        name: "FK_StatusTransitions_Revisions_RevisionId",
                        column: x => x.RevisionId,
                        principalTable: "Revisions",
                        principalColumn: "RevisionId");
                    table.ForeignKey(
                        name: "FK_StatusTransitions_Submittals_SubmittalId",
                        column: x => x.SubmittalId,
                        principalTable: "Submittals",
                        principalColumn: "SubmittalId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StatusTransitions_Users_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Acknowledgements_AcknowledgedByUserId",
                table: "Acknowledgements",
                column: "AcknowledgedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Acknowledgements_RevisionId",
                table: "Acknowledgements",
                column: "RevisionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Files_StoragePath",
                table: "Files",
                column: "StoragePath",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectMemberships_AddedByUserId",
                table: "ProjectMemberships",
                column: "AddedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectMemberships_UserId_ProjectId",
                table: "ProjectMemberships",
                columns: new[] { "UserId", "ProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_Projects_CreatedByUserId",
                table: "Projects",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Projects_Number",
                table: "Projects",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Projects_Status",
                table: "Projects",
                column: "Status")
                .Annotation("SqlServer:Include", new[] { "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectSpecSections_SelectedByUserId",
                table: "ProjectSpecSections",
                column: "SelectedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectSpecSections_SpecSectionId_ProjectId",
                table: "ProjectSpecSections",
                columns: new[] { "SpecSectionId", "ProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_ResponsibleCompanies_Status",
                table: "ResponsibleCompanies",
                column: "Status")
                .Annotation("SqlServer:Include", new[] { "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_ReturnByOverrides_OverriddenByUserId",
                table: "ReturnByOverrides",
                column: "OverriddenByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnByOverrides_RevisionId_OverriddenAt",
                table: "ReturnByOverrides",
                columns: new[] { "RevisionId", "OverriddenAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ReviewReassignments_NewReviewerUserId",
                table: "ReviewReassignments",
                column: "NewReviewerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewReassignments_PriorReviewerUserId",
                table: "ReviewReassignments",
                column: "PriorReviewerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewReassignments_ReassignedByUserId",
                table: "ReviewReassignments",
                column: "ReassignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewReassignments_ReviewId_ReassignedAt",
                table: "ReviewReassignments",
                columns: new[] { "ReviewId", "ReassignedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_AssignedByUserId",
                table: "Reviews",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_Decision_DecidedAt",
                table: "Reviews",
                columns: new[] { "Decision", "DecidedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_Reviewer_Undecided",
                table: "Reviews",
                column: "ReviewerUserId",
                filter: "[Decision] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_RevisionId",
                table: "Reviews",
                column: "RevisionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Revisions_ReturnByDate",
                table: "Revisions",
                column: "ReturnByDate")
                .Annotation("SqlServer:Include", new[] { "SubmittalId", "SubmittedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Revisions_SubmittalId_RevisionNumber",
                table: "Revisions",
                columns: new[] { "SubmittalId", "RevisionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Revisions_SubmittedByUserId_SubmittedAt",
                table: "Revisions",
                columns: new[] { "SubmittedByUserId", "SubmittedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SpecSections_Code",
                table: "SpecSections",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SpecSections_Status",
                table: "SpecSections",
                column: "Status")
                .Annotation("SqlServer:Include", new[] { "Code", "Title" });

            migrationBuilder.CreateIndex(
                name: "IX_StatusTransitions_ChangedAt",
                table: "StatusTransitions",
                column: "ChangedAt");

            migrationBuilder.CreateIndex(
                name: "IX_StatusTransitions_ChangedByUserId",
                table: "StatusTransitions",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StatusTransitions_RevisionId",
                table: "StatusTransitions",
                column: "RevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_StatusTransitions_SubmittalId_ChangedAt",
                table: "StatusTransitions",
                columns: new[] { "SubmittalId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SubmittalDocuments_RevisionId",
                table: "SubmittalDocuments",
                column: "RevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_SubmittalDocuments_UploadedByUserId",
                table: "SubmittalDocuments",
                column: "UploadedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Submittals_CreatedByUserId",
                table: "Submittals",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Submittals_CurrentRevisionId",
                table: "Submittals",
                column: "CurrentRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_Submittals_ProjectId_Status",
                table: "Submittals",
                columns: new[] { "ProjectId", "Status" })
                .Annotation("SqlServer:Include", new[] { "Title", "CurrentRevisionId", "ClosedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Submittals_ResponsibleCompanyId",
                table: "Submittals",
                column: "ResponsibleCompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Submittals_SpecSectionId",
                table: "Submittals",
                column: "SpecSectionId");

            migrationBuilder.CreateIndex(
                name: "IX_Submittals_Status",
                table: "Submittals",
                column: "Status")
                .Annotation("SqlServer:Include", new[] { "ProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_Role_Status",
                table: "Users",
                columns: new[] { "Role", "Status" });

            migrationBuilder.AddForeignKey(
                name: "FK_Acknowledgements_Revisions_RevisionId",
                table: "Acknowledgements",
                column: "RevisionId",
                principalTable: "Revisions",
                principalColumn: "RevisionId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ReturnByOverrides_Revisions_RevisionId",
                table: "ReturnByOverrides",
                column: "RevisionId",
                principalTable: "Revisions",
                principalColumn: "RevisionId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ReviewReassignments_Reviews_ReviewId",
                table: "ReviewReassignments",
                column: "ReviewId",
                principalTable: "Reviews",
                principalColumn: "ReviewId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Reviews_Revisions_RevisionId",
                table: "Reviews",
                column: "RevisionId",
                principalTable: "Revisions",
                principalColumn: "RevisionId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Revisions_Submittals_SubmittalId",
                table: "Revisions",
                column: "SubmittalId",
                principalTable: "Submittals",
                principalColumn: "SubmittalId",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Submittals_Revisions_CurrentRevisionId",
                table: "Submittals");

            migrationBuilder.DropTable(
                name: "Acknowledgements");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "Files");

            migrationBuilder.DropTable(
                name: "ProjectMemberships");

            migrationBuilder.DropTable(
                name: "ProjectSpecSections");

            migrationBuilder.DropTable(
                name: "ReturnByOverrides");

            migrationBuilder.DropTable(
                name: "ReviewReassignments");

            migrationBuilder.DropTable(
                name: "StatusTransitions");

            migrationBuilder.DropTable(
                name: "SubmittalDocuments");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Reviews");

            migrationBuilder.DropTable(
                name: "Revisions");

            migrationBuilder.DropTable(
                name: "Submittals");

            migrationBuilder.DropTable(
                name: "Projects");

            migrationBuilder.DropTable(
                name: "ResponsibleCompanies");

            migrationBuilder.DropTable(
                name: "SpecSections");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
