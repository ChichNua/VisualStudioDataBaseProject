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
    class OperationWitchMarks
    {
        //private SQLConnect con = new SQLConnect();

        //private DataTable MarksTable = new DataTable();
        //private DataTable ExamsComboBox = new DataTable();
        //private DataTable TableForMarks = new DataTable();

        public void CheckConnection()
        {
            if (SQLConnect.Connections == null)
            {
                SQLConnect.Connect();
            }
        }


        public void UploadInMark(
            int examId,
            ComboBox StudentSelectionForMarks,
            ComboBox MarkSelection)
        {
            if (StudentSelectionForMarks.SelectedValue == null)
                throw new ArgumentException("Не выбран студент.");

            if (MarkSelection.SelectedItem == null)
                throw new ArgumentException("Не выбрана оценка.");

            int studentId = Convert.ToInt32(StudentSelectionForMarks.SelectedValue);
            decimal markValue;
            if (!decimal.TryParse(MarkSelection.Text, out markValue))
                throw new ArgumentException("Оценка должна быть числом.");


            CheckConnection();
            SQLConnect.Connections.Open();
            try
            {
                FbCommand cmd = new FbCommand(@"
                    INSERT INTO MARKS (EXAM_ID, STUDENT_ID, MARK)
                    VALUES (@examId, @studentId, @mark)",
                SQLConnect.Connections);

                cmd.Parameters.AddWithValue("@examId", examId);
                cmd.Parameters.AddWithValue("@studentId", studentId);
                cmd.Parameters.AddWithValue("@mark", markValue); 

                cmd.ExecuteNonQuery();
            }
            finally
            {
                SQLConnect.Connections.Close();
            }
        }
        public void DeleteMarkData(int id)
        {
            SQLConnect.Connections.Open();
            FbCommand Delete = new FbCommand($"delete from marks where marks.id = {id}", SQLConnect.Connections);
            Delete.CommandType = CommandType.Text;
            Delete.ExecuteNonQuery();
            SQLConnect.Connections.Close();
        }
    }
}
