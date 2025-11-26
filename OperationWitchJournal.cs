using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FirebirdSql.Data.FirebirdClient;
using System.Windows.Forms;
using System.IO;
using System.Drawing.Imaging;
using System.Drawing;

namespace CursedWork
{
    class OperationWitchJournal
    {
        private SQLConnect con = new SQLConnect();

        private DataTable JournalTable = new DataTable();
        //private DataTable StudentKr = new DataTable();
        //private DataTable helperStud = new DataTable();

        public void CheckConnection()
        {
            if (SQLConnect.Connections == null)
            {
                SQLConnect.Connect();
            }
        }

        public void FillTableJournal(DataGridView Journal, int groupId)
        {
            CheckConnection();
            SQLConnect.Connections.Open();
            JournalTable.Clear();

            FbCommand GetTable = new FbCommand(@"
                SELECT
                    j.ID,
                    s.NAME || ' ' || s.LASTNAME || ' ' || s.PATRONYMIC AS STUDENT_FIO,
                    subj.LABEL AS SUBJECT_NAME,
                    t.LASTNAME || ' ' || t.NAME || ' ' || t.PATRONYMIC AS TEACHER_FIO,
                    j.EVENT_DATE,
                    j.ABSENCE
                FROM JOURNAL j
                JOIN STUDENTS s ON j.STUDENT_ID = s.ID
                JOIN SUBJECTS subj ON j.SUBJECT_ID = subj.ID
                JOIN TEACHERS t ON j.TEACHER_ID = t.ID
                WHERE s.GROUP_ID = @groupId
                ORDER BY j.EVENT_DATE DESC
            ", SQLConnect.Connections);

            GetTable.Parameters.AddWithValue("@groupId", groupId);
            GetTable.CommandType = CommandType.Text;

            FbDataReader ReadDate = GetTable.ExecuteReader();
            JournalTable.Load(ReadDate);
            Journal.DataSource = JournalTable;
            Journal.Columns[0].Visible = false;
            SQLConnect.Connections.Close();
        }

        public void UploadInJournal(
            ComboBox SubjectSelectionForJournal,
            ComboBox StudentSelectionForJournal,
            DateTimePicker DateOfJournal,
            CheckBox AbsenceCheckBox)
        {
            // Проверка входных данных
            if (SubjectSelectionForJournal.SelectedValue == null ||
                StudentSelectionForJournal.SelectedValue == null)
            {
                throw new ArgumentException("Не выбран предмет или студент.");
            }

            int subjectId = Convert.ToInt32(SubjectSelectionForJournal.SelectedValue);
            int studentId = Convert.ToInt32(StudentSelectionForJournal.SelectedValue);
            DateTime eventDate = DateOfJournal.Value.Date; 
            bool absence = AbsenceCheckBox.Checked;

            // Получить TEACHER_ID по SUBJECT_ID
            int teacherId;
            CheckConnection();
            SQLConnect.Connections.Open();
            try
            {
                FbCommand getTeacherCmd = new FbCommand(
                    "SELECT TEACHER_ID FROM SUBJECTS WHERE ID = @subjectId",
                    SQLConnect.Connections);
                getTeacherCmd.Parameters.AddWithValue("@subjectId", subjectId);
                object result = getTeacherCmd.ExecuteScalar();

                if (result == null || result == DBNull.Value)
                    throw new InvalidOperationException("Не удалось найти учителя для выбранного предмета.");

                teacherId = Convert.ToInt32(result);
            }
            finally
            {
                SQLConnect.Connections.Close();
            }

            // Вставить запись в JOURNAL
            CheckConnection();
            SQLConnect.Connections.Open();
            try
            {
                FbCommand insertCmd = new FbCommand(@"
                    INSERT INTO JOURNAL (TEACHER_ID, SUBJECT_ID, STUDENT_ID, EVENT_DATE, ABSENCE)
                    VALUES (@teacherId, @subjectId, @studentId, @eventDate, @absence)",
                SQLConnect.Connections);

                insertCmd.Parameters.AddWithValue("@teacherId", teacherId);
                insertCmd.Parameters.AddWithValue("@subjectId", subjectId);
                insertCmd.Parameters.AddWithValue("@studentId", studentId);
                insertCmd.Parameters.AddWithValue("@eventDate", eventDate);
                insertCmd.Parameters.AddWithValue("@absence", absence);

                insertCmd.ExecuteNonQuery();
            }
            finally
            {
                SQLConnect.Connections.Close();
            }
        }

        public void DeleteJournalData(int id)
        {
            SQLConnect.Connections.Open();
            FbCommand DeleteStudent = new FbCommand($"delete from journal where journal.id = {id}", SQLConnect.Connections);
            DeleteStudent.CommandType = CommandType.Text;
            DeleteStudent.ExecuteNonQuery();
            SQLConnect.Connections.Close();
        }
    }
}
