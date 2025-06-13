using System.Collections.Generic;
using UnityEngine;

namespace ToyBox3D
{
    [CreateAssetMenu(fileName = "ToyBlockCollection", menuName = "ToyBox3D/ToyBlockCollection")]
    public class ToyBlockCollection : ScriptableObject
    {
        public List<ToyBlock> blocks = new();
    }
}