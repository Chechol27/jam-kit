using System;
using System.Collections.Generic;
using UnityEngine;

public class ServiceGraph
{
    struct ServiceNode
    {
        public Type type;
        public int[] children;
    }

    private List<ServiceNode> nodes;

    public ServiceGraph()
    {
        
    }
}
