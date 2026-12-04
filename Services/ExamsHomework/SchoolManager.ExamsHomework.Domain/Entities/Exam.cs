using BuildingBlocks;
using System;
using System.Collections.Generic;
using System.Text;

namespace SchoolManager.ExamsHomework.Domain
{
    public sealed class Exam : BaseEntity
    {
        public Guid SubjectId { get; private set; }
        public Guid StageId { get; private set; }
        public Guid GradeId { get; private set; }
        public Guid? SectionId { get; private set; } // Optional: null = exam for the whole grade
        public Guid AcademicYearId { get; private set; }
        public Guid SemesterId { get; private set; }
        /// <summary>Teacher who added the exam from the teacher app; null for exams added by the school</summary>
        public Guid? TeacherId { get; private set; }

        public ExamType ExamType { get; private set; }
        /// <summary>Month of a Monthly exam (1 = January … 12 = December); null for the other types.</summary>
        public int? Month { get; private set; }
        public DateOnly ExamDate { get; private set; }
        public TimeOnly StartTime { get; private set; }
        public TimeOnly EndTime { get; private set; }
        public double Duration { get; private set; }

        /// <summary>Full mark of the exam (maximum score a student can get)</summary>
        public double Weight { get; private set; }
        /// <summary>Minimum score to pass (0..Weight)</summary>
        public double SuccessScore { get; private set; }

        public string? AnswerModelUrl { get; private set; } // نموذج الإجابة (ملف)

        /// <summary>Second final only: the Final exam it is the resit of</summary>
        public Guid? OriginalExamId { get; private set; }

        /// <summary>
        /// Midterm / Final / Second final: the results are hidden from parents until approved (اعتماد النتيجة).
        /// ResultApprovedAt / By: the last approval (kept when it is withdrawn).
        /// </summary>
        public bool IsResultApproved { get; private set; }
        public DateTime? ResultApprovedAt { get; private set; }
        public Guid? ResultApprovedBy { get; private set; }

        public AuditInfo AuditInfo { get; private set; }
        public List<ExamResult> ExamResults { get; private set; } = new();



        private Exam() { }

        public Exam(
            Guid subjectId,
            Guid stageId,
            Guid gradeId,
            Guid? sectionId,
            Guid academicYearId,
            Guid semesterId,
            ExamType examType,
            int? month,
            DateOnly examDate,
            TimeOnly startTime,
            TimeOnly endTime,
            double duration,
            double weight,
            double successScore,
            string? answerModelUrl,
            AuditInfo auditInfo)
        {
            Weight = weight;
            SuccessScore = successScore;
            SubjectId = subjectId;
            StageId = stageId;
            GradeId = gradeId;
            SectionId = SectionFor(examType, sectionId);
            AcademicYearId = academicYearId;
            SemesterId = semesterId;
            ExamType = examType;
            Month = MonthFor(examType, month);
            ExamDate = examDate;
            StartTime = startTime;
            EndTime = endTime;
            Duration = duration;
            AnswerModelUrl = answerModelUrl;

            AuditInfo = auditInfo;
        }

        public void Update(Guid subjectId,
            Guid stageId,
            Guid gradeId,
            Guid? sectionId,
            Guid academicYearId,
            Guid semesterId,
            ExamType examType,
            int? month,
            DateOnly examDate,
            TimeOnly startTime,
            TimeOnly endTime,
            double duration,
            double weight,
            double successScore,
            string? answerModelUrl, AuditInfo auditInfo)
        {
            Weight = weight;
            SuccessScore = successScore;
            SubjectId = subjectId;
            StageId = stageId;
            GradeId = gradeId;
            SectionId = SectionFor(examType, sectionId);
            AcademicYearId = academicYearId;
            SemesterId = semesterId;
            ExamType = examType;
            Month = MonthFor(examType, month);
            ExamDate = examDate;
            StartTime = startTime;
            EndTime = endTime;
            Duration = duration;
            AnswerModelUrl = answerModelUrl;
            AuditInfo = auditInfo;
        }

        /// <summary>Second final: the Final it is the resit of (cleared for the other types)</summary>
        public void LinkOriginal(Guid? originalExamId) =>
            OriginalExamId = ExamType == ExamType.SecondFinal ? originalExamId : null;

        /// <summary>The exam belongs to this teacher (teacher app)</summary>
        public void AssignTeacher(Guid teacherId) => TeacherId = teacherId;

        /// <summary>
        /// Midterm, Final and Second final exams are for the whole grade (one per grade, subject and year): no section,
        /// committees and seat numbers, results approved before parents see them.
        /// </summary>
        public static bool IsGradeWide(ExamType examType) =>
            examType is ExamType.MidTerm or ExamType.Final or ExamType.SecondFinal;

        public bool HasCommittees => IsGradeWide(ExamType);
        public bool NeedsResultApproval => IsGradeWide(ExamType);

        /// <summary>Whether parents may see the results (approved, or a type that needs no approval)</summary>
        public bool IsResultVisibleToFamily => !NeedsResultApproval || IsResultApproved;

        /// <summary>Same day and overlapping times</summary>
        public bool OverlapsWith(Exam other) =>
            ExamDate == other.ExamDate && StartTime < other.EndTime && other.StartTime < EndTime;

        public void ApproveResult(Guid approvedBy, DateTime approvedAt)
        {
            if (!NeedsResultApproval) throw new DomainRuleException("ApprovalNotNeeded");
            if (IsResultApproved) throw new DomainRuleException("ResultAlreadyApproved");
            IsResultApproved = true;
            ResultApprovedAt = approvedAt;
            ResultApprovedBy = approvedBy;
        }

        public void UnapproveResult()
        {
            if (!IsResultApproved) throw new DomainRuleException("ResultNotApproved");
            IsResultApproved = false;
        }

        /// <summary>Scores (and the exam itself) can't change once the result is approved: withdraw the approval first</summary>
        public void EnsureResultsEditable()
        {
            if (IsResultApproved) throw new DomainRuleException("ResultApproved");
        }

        /// <summary>A whole-grade exam has no section</summary>
        private static Guid? SectionFor(ExamType examType, Guid? sectionId) => IsGradeWide(examType) ? null : sectionId;

        /// <summary>Only Monthly exams have a month</summary>
        private static int? MonthFor(ExamType examType, int? month) => examType == ExamType.Monthly ? month : null;

        /// <summary>A score passes when it reaches the success score</summary>
        public bool IsPassed(double score) => score >= SuccessScore;
    }

}
