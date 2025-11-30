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
    class OperationWitchSubject
    {
        private SQLConnect con = new SQLConnect();

        private DataTable SubjectTable = new DataTable();
        private DataTable SubjectComboBox = new DataTable();
        //private DataTable StudentKr = new DataTable();
        //private DataTable helperStud = new DataTable();

        public void CheckConnection()
        {
            if (SQLConnect.Connections == null)
            {
                SQLConnect.Connect();
            }
        }

        public void FillTableSubject(DataGridView Subject)
        {
            CheckConnection();
            SQLConnect.Connections.Open();
            SubjectTable.Clear();
            FbCommand GetTable = new FbCommand(@"
                    SELECT
                    s.ID,
                    g.LABEL AS GROUP_NAME,
                    t.LASTNAME || ' ' || t.NAME || ' ' || t.PATRONYMIC AS TEACHER_FIO,
                    s.LABEL AS SUBJECT_NAME
                FROM SUBJECTS s
                LEFT JOIN GROUPS g ON s.GROUP_ID = g.ID
                LEFT JOIN TEACHERS t ON s.TEACHER_ID = t.ID
            ", SQLConnect.Connections);
            GetTable.CommandType = CommandType.Text;
            FbDataReader ReadDate = GetTable.ExecuteReader();
            SubjectTable.Load(ReadDate);
            Subject.DataSource = SubjectTable;
            Subject.Columns[0].Visible = false;
            SQLConnect.Connections.Close();
        }

        public void UploadInSubject(
                ComboBox group_id,
                ComboBox teacher_id,
                string label
            )
        {
            object groupIdValue = group_id.SelectedValue;
            if (groupIdValue == null || groupIdValue == DBNull.Value)
            {
                throw new ArgumentException("Группа не выбрана.");
            }

            object teacherIdValue = teacher_id.SelectedValue;
            if (teacherIdValue == null || teacherIdValue == DBNull.Value)
            {
                throw new ArgumentException("Учитель не выбран.");
            }

            string sql = @"
                INSERT INTO SUBJECTS (TEACHER_ID, GROUP_ID, LABEL)
                VALUES (@teacherId, @groupId, @label)";

            using (var cmd = new FbCommand(sql, SQLConnect.Connections))
            {
                cmd.Parameters.AddWithValue("@teacherId", teacherIdValue);
                cmd.Parameters.AddWithValue("@groupId", groupIdValue);
                cmd.Parameters.AddWithValue("@label", label ?? "");
                SQLConnect.Connections.Open();
                try
                {
                    cmd.ExecuteNonQuery();
                }
                finally
                {
                    SQLConnect.Connections.Close();
                }
            }
        }

        public void DeleteSubjectData(int id)
        {
            CheckConnection();
            SQLConnect.Connections.Open();
            try
            {
                // Удаляем оценки (MARKS)
                using (var cmd = new FbCommand(@"
                    DELETE FROM MARKS 
                    WHERE EXAM_ID IN (
                        SELECT ID FROM EXAMS WHERE SUBJECT_ID = @subjectId
                )", SQLConnect.Connections))
                {
                    cmd.Parameters.AddWithValue("@subjectId", id);
                    cmd.ExecuteNonQuery();
                }

                // Удаляем экзамены (EXAMS)
                using (var cmd = new FbCommand("DELETE FROM EXAMS WHERE SUBJECT_ID = @subjectId", SQLConnect.Connections))
                {
                    cmd.Parameters.AddWithValue("@subjectId", id);
                    cmd.ExecuteNonQuery();
                }

                // Удаляем записи из журнала (JOURNAL)
                using (var cmd = new FbCommand("DELETE FROM JOURNAL WHERE SUBJECT_ID = @subjectId", SQLConnect.Connections))
                {
                    cmd.Parameters.AddWithValue("@subjectId", id);
                    cmd.ExecuteNonQuery();
                }

                // Удаляем дисциплину
                using (var cmd = new FbCommand("DELETE FROM SUBJECTS WHERE ID = @subjectId", SQLConnect.Connections))
                {
                    cmd.Parameters.AddWithValue("@subjectId", id);
                    cmd.ExecuteNonQuery();
                }
            }
            finally
            {
                SQLConnect.Connections.Close();
            }

            /*
            SQLConnect.Connections.Open();
            FbCommand DeleteStudent = new FbCommand($"delete from subjects where subjects.id = {id}", SQLConnect.Connections);
            DeleteStudent.CommandType = CommandType.Text;
            DeleteStudent.ExecuteNonQuery();
            SQLConnect.Connections.Close();
            */
        }

        public void GetSubjectForJournal(ComboBox SubjectSelectionForJournal, int groupId)
        {
            CheckConnection();
            SQLConnect.Connections.Open();
            SubjectComboBox.Clear(); 

            FbCommand GetTable = new FbCommand(
                "SELECT ID, LABEL FROM SUBJECTS WHERE GROUP_ID = @groupId ORDER BY LABEL ASC;",
                SQLConnect.Connections
            );
            GetTable.Parameters.AddWithValue("@groupId", groupId);
            GetTable.CommandType = CommandType.Text;

            FbDataReader ReadDate = GetTable.ExecuteReader();
            SubjectComboBox.Load(ReadDate); 

            SubjectSelectionForJournal.DataSource = SubjectComboBox;
            SubjectSelectionForJournal.DisplayMember = "LABEL";
            SubjectSelectionForJournal.ValueMember = "ID";

            SQLConnect.Connections.Close();
        }
    }
}
