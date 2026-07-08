using System.Collections.Generic;
using UnityEngine;

public class EventQueueManager : Singleton<EventQueueManager>
{

    readonly Queue<ICommand> queue = new Queue<ICommand>();

    public void Enqueue(ICommand command)
    {
        if (command != null)
            queue.Enqueue(command);
    }

    void LateUpdate()
    {
        while (queue.Count > 0)
            queue.Dequeue().Execute();
    }
}
