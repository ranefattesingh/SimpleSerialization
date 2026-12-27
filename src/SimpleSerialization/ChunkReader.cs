using System;
using System.Collections.Generic;
using System.IO;

namespace SimpleDataSerialization
{
    /// <summary>Reads text that is produced piece by piece, so that it is never in memory as a whole.</summary>
    internal sealed class ChunkReader : TextReader
    {
        private readonly IEnumerator<string> chunks;
        private string chunk = string.Empty;
        private int position;

        public ChunkReader(IEnumerable<string> chunks)
        {
            this.chunks = chunks.GetEnumerator();
        }

        public override int Peek() => Fill() ? chunk[position] : -1;

        public override int Read() => Fill() ? chunk[position++] : -1;

        public override int Read(char[] buffer, int index, int count)
        {
            if (count == 0 || !Fill())
            {
                return 0;
            }

            int copied = Math.Min(count, chunk.Length - position);
            chunk.CopyTo(position, buffer, index, copied);
            position += copied;
            return copied;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                chunks.Dispose();
            }

            base.Dispose(disposing);
        }

        private bool Fill()
        {
            while (position == chunk.Length)
            {
                if (!chunks.MoveNext())
                {
                    return false;
                }

                chunk = chunks.Current;
                position = 0;
            }

            return true;
        }
    }
}
