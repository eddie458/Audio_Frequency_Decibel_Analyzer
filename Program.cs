using System;
using System.Linq;
using NAudio.Wave;
using MathNet.Numerics;
using MathNet.Numerics.IntegralTransforms;

namespace AudioFFT
{
    class Program
    {
        static void Main(string[] args)
        {
            // Variables usadas para parametros de la grabacion de Audio
            int sampleRate = 44100; // Configura grabacion de audio a 44.1 kHz
            int seconds = 2;        // Graba audio por 2 segundos para analisis
            int bufferSize = sampleRate * seconds;      // Numero de muestras usadas para la grabacion

            // Se inicializa el objeto de la clase WaveInEvent, usado para grabar audio 
            using (var waveIn = new WaveInEvent())
            {
                int bytesRecorded = 0;

                // Arreglo que sera usado para guardar las muestras grabadas por el microfono
                byte[] buffer = new byte[bufferSize * 2];   // Audio 16-bit, 2 bytes por muestra

                // Evento que se llama para grabar el audio
                void OnDataAvailable(object sender, WaveInEventArgs e)
                {
                    int bytesToCopy = Math.Min(e.BytesRecorded, buffer.Length - bytesRecorded);
                    Array.Copy(e.Buffer, 0, buffer, bytesRecorded, bytesToCopy);
                    bytesRecorded += bytesToCopy;
                }

                waveIn.WaveFormat = new WaveFormat(sampleRate, 1);  // Audio se grabara a 44.1 kHz, con un solo canal Mono
                waveIn.DataAvailable += OnDataAvailable;            // Cuando haya datos disponibles, se llama el evento que guarda los bytes obtenidos

                // Se llama el metodo de iniciacion de grabacion de la clase WaveInEvent
                waveIn.StartRecording();

                Console.WriteLine("Grabando...");

                // La grabacion continua por el tiempo especificado en la variable seconds
                System.Threading.Thread.Sleep(seconds * 1000);

                // Se llama el metodo de parar grabacion de la clase WaveInEvent
                waveIn.StopRecording();

                Console.WriteLine("Grabacion finalizada.");

                // Se convierte el arreglo de tipo bytes a otro arreglo de tipo float
                float[] audioData = new float[bufferSize];

                for (int i = 0; i < bufferSize; i++)
                {
                    audioData[i] = BitConverter.ToInt16(buffer, i * 2) / 32768f; // Se normalizan los valores de [-1, 1]
                }

                // Se aplica una ventana de Hamming para reducir distorcion espectral y para mejorar la precision en el analisis FFT
                var window = Window.Hamming(bufferSize);

                for (int i = 0; i < bufferSize; i++)
                {
                    audioData[i] *= (float) window[i];
                }

                // Calculo de la tranformada de Fourier usando muestras obtenidas
                Complex32[] fftBuffer = new Complex32[bufferSize];

                for (int i = 0; i < bufferSize; i++)
                {
                    fftBuffer[i] = new Complex32(audioData[i], 0);  // Solo se usa la parte real del numero complejo
                }
                Fourier.Forward(fftBuffer, FourierOptions.Default);

                // Encontrar la frecuencia primaria obtenida en la FFT
                float maxMagnitude = 0;
                int maxIndex = 0;

                for (int i = 0; i < bufferSize / 2; i++)
                {
                    float magnitude = fftBuffer[i].Magnitude;
                    if (magnitude > maxMagnitude)
                    {
                        maxMagnitude = magnitude;
                        maxIndex = i;
                    }
                }

                float primaryFrequency = maxIndex * sampleRate / bufferSize;

                // Se calcula el valor decibel a obtener
                float calibration = 7.4247f; // Valor usado para calibrar el valor decibel obtenido
                float decibels = calibration * (20 * (float)Math.Log10(maxMagnitude));

                Console.WriteLine($"Frecuencia Primaria: {primaryFrequency} Hz");
                Console.WriteLine($"Valor Decibel: {decibels} dB");
                Console.ReadKey();
            }
        }
    }
}