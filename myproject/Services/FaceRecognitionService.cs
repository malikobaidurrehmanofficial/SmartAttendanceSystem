using OpenCvSharp;
using OpenCvSharp.Extensions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using myproject.Data;
using myproject.Models;
using System.Drawing;
using System.IO;

namespace myproject.Services
{
     public class FaceRecognitionService
     {
          private readonly ApplicationDbContext _db;
          private readonly FaceEmbeddingService _embeddingService;
          private readonly string _cascadePath;

          public FaceRecognitionService(
              ApplicationDbContext db,
              FaceEmbeddingService embeddingService,
              IWebHostEnvironment env)
          {
               _db = db;
               _embeddingService = embeddingService;

               _cascadePath = Path.Combine(
                   env.WebRootPath,
                   "models",
                   "haarcascade_frontalface_default.xml"
               );
          }

          public Student? IdentifyStudentFromFrame(byte[] imageBytes)
          {
               // 1️⃣ Decode image bytes to OpenCV Mat
               Mat mat = Mat.FromImageData(imageBytes, ImreadModes.Color);

               // 2️⃣ Detect faces
               using var cascade = new CascadeClassifier(_cascadePath);
               var faces = cascade.DetectMultiScale(mat, 1.1, 4);

               if (faces.Length == 0)
                    return null;

               // 3️⃣ Take first face
               Rect faceRect = faces[0];

               // Reject small / unclear faces
               if (faceRect.Width < 80 || faceRect.Height < 80)
                    return null;

               Mat faceMat = new Mat(mat, faceRect);

               // 4️⃣ Convert OpenCV Mat → ImageSharp Image<Rgb24>
               using var bitmap = faceMat.ToBitmap();
               using var ms = new MemoryStream();
               bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
               ms.Position = 0;

               using Image<Rgb24> faceImg =
                   SixLabors.ImageSharp.Image.Load<Rgb24>(ms);

               // 5️⃣ Generate embedding
               float[] inputEmbedding =
                   _embeddingService.GenerateEmbedding(faceImg);

               // 6️⃣ Compare with DB embeddings
               double bestScore = 0;
               double secondBestScore = 0;
               Student? bestStudent = null;

               foreach (var student in _db.Students.ToList())
               {
                    if (string.IsNullOrWhiteSpace(student.FaceEmbeddingJson))
                         continue;

                    float[] dbEmbedding = student.FaceEmbeddingJson
                        .Split(',')
                        .Select(float.Parse)
                        .ToArray();

                    double similarity =
                        CosineSimilarity(inputEmbedding, dbEmbedding);

                    if (similarity > bestScore)
                    {
                         secondBestScore = bestScore;
                         bestScore = similarity;
                         bestStudent = student;
                    }
                    else if (similarity > secondBestScore)
                    {
                         secondBestScore = similarity;
                    }
               }

               // 7️⃣ Decision logic (Option A)
               const double MIN_SIMILARITY = 0.75;
               const double MIN_GAP = 0.10;

               if (bestScore > MIN_SIMILARITY &&
                   (bestScore - secondBestScore) > MIN_GAP)
               {
                    return bestStudent;
               }

               // ❌ Unknown person
               return null;
          }

          // --------------------------------------------------
          // Cosine similarity
          // --------------------------------------------------
          private double CosineSimilarity(float[] a, float[] b)
          {
               double dot = 0, na = 0, nb = 0;

               for (int i = 0; i < a.Length; i++)
               {
                    dot += a[i] * b[i];
                    na += a[i] * a[i];
                    nb += b[i] * b[i];
               }

               return dot / (Math.Sqrt(na) * Math.Sqrt(nb));
          }
     }
}
