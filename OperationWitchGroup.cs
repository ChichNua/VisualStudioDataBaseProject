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

namespace CursedWork
{
    class OperationWitchGroup
    {
        private SQLConnect con = new SQLConnect();
        private DataTable GroupTable = new DataTable();
        private DataTable StudentsFromGroupTable = new DataTable();
        private DataTable GroupComboBox = new DataTable();

        public void CheckConnection()
        {
            if (SQLConnect.Connections == null)
            {
                SQLConnect.Connect();
            }
        }

        public void GetTableGroup(ComboBox GroupsSelection)
        {
            CheckConnection();
            SQLConnect.Connections.Open();
            GroupComboBox.Clear();
            FbCommand GetTable = new FbCommand(
                "SELECT * from GROUPS ORDER BY id ASC;",
                SQLConnect.Connections
            );
            GetTable.CommandType = CommandType.Text;
            FbDataReader ReadDate = GetTable.ExecuteReader();
            GroupComboBox.Load(ReadDate);
            GroupsSelection.DataSource = GroupComboBox;

            // Устанавливаем источник данных
            GroupsSelection.DataSource = GroupComboBox;
            GroupsSelection.DisplayMember = "label";
            GroupsSelection.ValueMember = "id";

            SQLConnect.Connections.Close();
        }

        public void FillTableGroup(DataGridView Group)
        {
            CheckConnection();
            SQLConnect.Connections.Open();
            GroupTable.Clear();
            FbCommand GetTable = new FbCommand(
                "SELECT ID, LABEL " +
                "FROM GROUPS " +
                "ORDER BY ID ASC;",
                SQLConnect.Connections
            );
            GetTable.CommandType = CommandType.Text;
            FbDataReader ReadDate = GetTable.ExecuteReader();
            GroupTable.Load(ReadDate);
            Group.DataSource = GroupTable;
            Group.Columns[0].Visible = false;
            //Group.Columns[1].Visible = false;
            SQLConnect.Connections.Close();
        }

        public void UploadInGroup(string label)
        {
            if (string.IsNullOrEmpty(label))
                throw new ArgumentException("Название группы не может быть пустым.");

            SQLConnect.Connections.Open();
            try
            {
                // Получить текущий максимальный ID для автоинкремента
                int nextId;
                using (var cmdMax = new FbCommand("SELECT COALESCE(MAX(ID), 0) FROM GROUPS", SQLConnect.Connections))
                {
                    object result = cmdMax.ExecuteScalar();
                    nextId = Convert.ToInt32(result) + 1;
                }

                // Вставить новую запись
                string sql = "INSERT INTO GROUPS (ID, LABEL) VALUES (@id, @label)";
                using (var cmdInsert = new FbCommand(sql, SQLConnect.Connections))
                {
                    cmdInsert.Parameters.AddWithValue("@id", nextId);
                    cmdInsert.Parameters.AddWithValue("@label", label.Trim());

                    cmdInsert.ExecuteNonQuery();
                }
            }
            finally
            {
                SQLConnect.Connections.Close();
            }
        }

        public void GetStudentsFromGroupID(DataGridView Group, string id)
        {
            SQLConnect.Connections.Open();
            StudentsFromGroupTable.Clear();
            FbCommand GetTable = new FbCommand($"select ID, LASTNAME, NAME, PATRONYMIC from STUDENTS where GROUP_ID = {id}", SQLConnect.Connections);
            GetTable.CommandType = CommandType.Text;
            FbDataReader ReadDate = GetTable.ExecuteReader();
            StudentsFromGroupTable.Load(ReadDate);
            Group.DataSource = StudentsFromGroupTable;
            Group.Columns[0].Visible = false;
            SQLConnect.Connections.Close();
        }

        public bool IsGroupInUse(int groupId)
        {
            string sql = "SELECT COUNT(*) FROM STUDENTS WHERE GROUP_ID = @groupId";
            using (var cmd = new FbCommand(sql, SQLConnect.Connections))
            {
                cmd.Parameters.AddWithValue("@groupId", groupId);
                SQLConnect.Connections.Open();
                try
                {
                    var result = cmd.ExecuteScalar();
                    return Convert.ToInt32(result) > 0;
                }
                finally
                {
                    SQLConnect.Connections.Close();
                }
            }
        }

        public void DeleteGroupData(int id)
        {
            CheckConnection();
            SQLConnect.Connections.Open();
            try
            {
                // Удаляем оценки (MARKS)
                using (var cmd = new FbCommand(@"
                    DELETE FROM MARKS 
                    WHERE EXAM_ID IN (
                        SELECT e.ID 
                        FROM EXAMS e
                        JOIN SUBJECTS s ON e.SUBJECT_ID = s.ID
                        WHERE s.GROUP_ID = @groupId
                    )", SQLConnect.Connections))
                {
                    cmd.Parameters.AddWithValue("@groupId", id);
                    cmd.ExecuteNonQuery();
                }

                // Удаляем экзамены (EXAMS)
                using (var cmd = new FbCommand(@"
                    DELETE FROM EXAMS 
                    WHERE SUBJECT_ID IN (
                        SELECT ID FROM SUBJECTS WHERE GROUP_ID = @groupId
                    )", SQLConnect.Connections))
                {
                    cmd.Parameters.AddWithValue("@groupId", id);
                    cmd.ExecuteNonQuery();
                }

                // Удаляем записи журнала (JOURNAL)
                using (var cmd = new FbCommand(@"
                    DELETE FROM JOURNAL 
                    WHERE SUBJECT_ID IN (
                        SELECT ID FROM SUBJECTS WHERE GROUP_ID = @groupId
                    )", SQLConnect.Connections))
                {
                    cmd.Parameters.AddWithValue("@groupId", id);
                    cmd.ExecuteNonQuery();
                }

                // Удаляем все предметы, привязанные к группе
                using (var cmd = new FbCommand("DELETE FROM SUBJECTS WHERE GROUP_ID = @groupId", SQLConnect.Connections))
                {
                    cmd.Parameters.AddWithValue("@groupId", id);
                    cmd.ExecuteNonQuery();
                }

                // Удаляем группу
                using (var cmd = new FbCommand("DELETE FROM GROUPS WHERE ID = @groupId", SQLConnect.Connections))
                {
                    cmd.Parameters.AddWithValue("@groupId", id);
                    cmd.ExecuteNonQuery();
                }
            }
            finally
            {
                SQLConnect.Connections.Close();
            }

            /*
            SQLConnect.Connections.Open();
            FbCommand DeleteGroup = new FbCommand($"delete from groups where groups.id = {id}", SQLConnect.Connections);
            DeleteGroup.CommandType = CommandType.Text;
            DeleteGroup.ExecuteNonQuery();
            SQLConnect.Connections.Close();
            */
        }


        public void ChangeGroupOfStudent(int studentId, int newGroupId)
        {
            CheckConnection();
            SQLConnect.Connections.Open();

            FbCommand updateCmd = new FbCommand(
                "UPDATE STUDENTS SET GROUP_ID = @newGroupId WHERE ID = @studentId",
                SQLConnect.Connections
            );
            updateCmd.Parameters.AddWithValue("@newGroupId", newGroupId);
            updateCmd.Parameters.AddWithValue("@studentId", studentId);
            updateCmd.ExecuteNonQuery();

            SQLConnect.Connections.Close();
        }
    }
}
