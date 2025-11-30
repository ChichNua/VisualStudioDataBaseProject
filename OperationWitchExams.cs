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
    class OperationWitchExams
    {
        private SQLConnect con = new SQLConnect();

        private DataTable ExamsTable = new DataTable();
        private DataTable ExamsComboBox = new DataTable();
        private DataTable TableForMarks = new DataTable();

        public void CheckConnection()
        {
            if (SQLConnect.Connections == null)
            {
                SQLConnect.Connect();
            }
        }
        public void FillTableExams(DataGridView Exams, int groupId)
        {
            CheckConnection();
            SQLConnect.Connections.Open();
            ExamsTable.Clear();

            FbCommand GetTable = new FbCommand(@"
                SELECT 
                    e.ID,
                    e.TEACHER_ID,
                    e.SUBJECT_ID,
                    s.LABEL AS SUBJECT_NAME,
                    e.LABEL AS EXAM_TOPIC,
                    e.EVENT_DATE
                FROM EXAMS e
                JOIN SUBJECTS s ON e.SUBJECT_ID = s.ID
                WHERE s.GROUP_ID = @groupId
                ORDER BY e.ID ASC;
            ", SQLConnect.Connections);

            GetTable.Parameters.AddWithValue("@groupId", groupId);
            GetTable.CommandType = CommandType.Text;

            FbDataReader ReadDate = GetTable.ExecuteReader();
            ExamsTable.Load(ReadDate);
            Exams.DataSource = ExamsTable;
            Exams.Columns[0].Visible = false;
            Exams.Columns[1].Visible = false;
            Exams.Columns[2].Visible = false;

            SQLConnect.Connections.Close();
        }

        public void GetMarksFromExamsID(DataGridView Exams, string id)
        {
            SQLConnect.Connections.Open();
            TableForMarks.Clear();

            FbCommand GetTable = new FbCommand(@"
                SELECT 
                    m.ID,
                    s.LASTNAME || ' ' || s.NAME || ' ' || s.PATRONYMIC AS STUDENT_FIO,
                    m.MARK
                FROM MARKS m
                JOIN STUDENTS s ON m.STUDENT_ID = s.ID
                WHERE m.EXAM_ID = @examId
                ORDER BY s.LASTNAME, s.NAME
            ", SQLConnect.Connections);

            GetTable.Parameters.AddWithValue("@examId", id);
            GetTable.CommandType = CommandType.Text;

            FbDataReader ReadDate = GetTable.ExecuteReader();
            TableForMarks.Load(ReadDate);
            Exams.DataSource = TableForMarks;
            Exams.Columns[0].Visible = false;

            SQLConnect.Connections.Close();
        }

        public void UploadInExam(
            ComboBox SubjectSelectionForExam,
            DateTimePicker DateOfExam,
            string LabelOfExam)
        {
            // Проверка входных данных
            if (SubjectSelectionForExam.SelectedValue == null)
            {
                throw new ArgumentException("Не выбран предмет или студент.");
            }

            int subjectId = Convert.ToInt32(SubjectSelectionForExam.SelectedValue);
            DateTime eventDate = DateOfExam.Value.Date;
            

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
                    INSERT INTO EXAMS (TEACHER_ID, SUBJECT_ID, LABEL, EVENT_DATE)
                    VALUES (@teacherId, @subjectId, @label, @eventDate)",
                SQLConnect.Connections);

                insertCmd.Parameters.AddWithValue("@teacherId", teacherId);
                insertCmd.Parameters.AddWithValue("@subjectId", subjectId);
                insertCmd.Parameters.AddWithValue("@label", LabelOfExam);
                insertCmd.Parameters.AddWithValue("@eventDate", eventDate);

                insertCmd.ExecuteNonQuery();
            }
            finally
            {
                SQLConnect.Connections.Close();
            }
        }

        public void DeleteExamData(int id)
        {
            CheckConnection();
            SQLConnect.Connections.Open();
            try
            {
                // Удаляем оценки, связанные c экзаменом
                using (var cmd = new FbCommand("DELETE FROM MARKS WHERE EXAM_ID = @examId", SQLConnect.Connections))
                {
                    cmd.Parameters.AddWithValue("@examId", id);
                    cmd.ExecuteNonQuery();
                }

                // Удаляем экзамен
                using (var cmd = new FbCommand("DELETE FROM EXAMS WHERE ID = @examId", SQLConnect.Connections))
                {
                    cmd.Parameters.AddWithValue("@examId", id);
                    cmd.ExecuteNonQuery();
                }
            }
            finally
            {
                SQLConnect.Connections.Close();
            }

            /*
            SQLConnect.Connections.Open();
            FbCommand Delete = new FbCommand($"delete from exams where exams.id = {id}", SQLConnect.Connections);
            Delete.CommandType = CommandType.Text;
            Delete.ExecuteNonQuery();
            SQLConnect.Connections.Close();
            */
        }
    }
}
