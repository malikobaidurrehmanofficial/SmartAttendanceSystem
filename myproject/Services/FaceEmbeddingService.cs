using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace myproject.Services
{
     public class FaceEmbeddingService
     {
          private readonly InferenceSession _session;

          public FaceEmbeddingService(IWebHostEnvironment env)
          {
               string modelPath = Path.Combine(env.WebRootPath, "models", "model.onnx");
               _session = new InferenceSession(modelPath);
          }

          // Convert face image → 512D embedding vector
          public float[] GenerateEmbedding(Image<Rgb24> img)
          {
               // 1. Resize image to 112×112 (ArcFace standard)
               img.Mutate(x => x.Resize(new SixLabors.ImageSharp.Size(112, 112)));

               // 2. Create input tensor in CHW format
               var input = new DenseTensor<float>(new[] { 1, 3, 112, 112 });

               img.ProcessPixelRows(accessor =>
               {
                    for (int y = 0; y < 112; y++)
                    {
                         var row = accessor.GetRowSpan(y);
                         for (int x = 0; x < 112; x++)
                         {
                              // ArcFace preprocessing: (pixel - 127.5) / 128
                              input[0, 0, y, x] = (row[x].R - 127.5f) / 128f;
                              input[0, 1, y, x] = (row[x].G - 127.5f) / 128f;
                              input[0, 2, y, x] = (row[x].B - 127.5f) / 128f;
                         }
                    }
               });

               // 3. Run ONNX model
               var inputs = new List<NamedOnnxValue>
    {
        NamedOnnxValue.CreateFromTensor("data", input)
    };

               using IDisposableReadOnlyCollection<DisposableNamedOnnxValue> results = _session.Run(inputs);

               float[] embedding = results.First().AsEnumerable<float>().ToArray();

               // 4. L2 Normalize embedding (VERY IMPORTANT)
               float sum = 0f;
               for (int i = 0; i < embedding.Length; i++)
                    sum += embedding[i] * embedding[i];

               float norm = (float)Math.Sqrt(sum);

               for (int i = 0; i < embedding.Length; i++)
                    embedding[i] /= norm;

               return embedding;
          }


     }
}
