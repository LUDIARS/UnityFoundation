using System.Collections.Generic;
using static Foundation.GLabHub.GLabHubJsonAccess;

namespace Foundation.GLabHub
{
    /// <summary>Sprint header of <c>sprint.current</c>.</summary>
    public sealed class GLabHubSprintInfo
    {
        public string Name;
        public string Goal;
        public string StartAt;
        public string EndAt;

        /// <summary>0..1 share of the sprint period that has elapsed.</summary>
        public double ElapsedRatio;

        /// <summary>0..1 share of the sprint's tasks that are done.</summary>
        public double CompletedRatio;

        /// <summary>Positive when work lags behind time (elapsed − completed).</summary>
        public double Lag => ElapsedRatio - CompletedRatio;

        public static GLabHubSprintInfo FromJson(Dictionary<string, object> o)
        {
            return new GLabHubSprintInfo
            {
                Name = Str(o, "name"),
                Goal = Str(o, "goal"),
                StartAt = Str(o, "startAt"),
                EndAt = Str(o, "endAt"),
                ElapsedRatio = Clamp01(Num(o, "elapsedRatio")),
                CompletedRatio = Clamp01(Num(o, "completedRatio")),
            };
        }

        static double Clamp01(double v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }

    public sealed class GLabHubSprintTask
    {
        public string Id;
        public string Title;
        public string Status;
        public string Assignee;
        public string Due;
        public string Url;

        public static GLabHubSprintTask FromJson(Dictionary<string, object> o)
        {
            return new GLabHubSprintTask
            {
                Id = Str(o, "id"),
                Title = Str(o, "title"),
                Status = Str(o, "status"),
                Assignee = Str(o, "assignee"),
                Due = Str(o, "due"),
                Url = Str(o, "url"),
            };
        }
    }

    /// <summary><c>sprint.current</c> result (Terpsichore sprint view).</summary>
    public sealed class GLabHubSprintSnapshot
    {
        public string Project;

        /// <summary>Null when the project has no active sprint.</summary>
        public GLabHubSprintInfo Sprint;

        public List<GLabHubSprintTask> Tasks = new List<GLabHubSprintTask>();
        public string UpdatedAt;

        /// <summary>Tasks grouped by status, in first-seen order of statuses.</summary>
        public List<KeyValuePair<string, List<GLabHubSprintTask>>> TasksByStatus()
        {
            var order = new List<string>();
            var groups = new Dictionary<string, List<GLabHubSprintTask>>();
            foreach (var t in Tasks)
            {
                var key = string.IsNullOrEmpty(t.Status) ? "(未設定)" : t.Status;
                if (!groups.TryGetValue(key, out var list))
                {
                    list = new List<GLabHubSprintTask>();
                    groups[key] = list;
                    order.Add(key);
                }
                list.Add(t);
            }

            var result = new List<KeyValuePair<string, List<GLabHubSprintTask>>>();
            foreach (var key in order) result.Add(new KeyValuePair<string, List<GLabHubSprintTask>>(key, groups[key]));
            return result;
        }

        public static GLabHubSprintSnapshot FromJson(Dictionary<string, object> o)
        {
            var sprint = Obj(o, "sprint");
            return new GLabHubSprintSnapshot
            {
                Project = Str(o, "project"),
                Sprint = sprint != null ? GLabHubSprintInfo.FromJson(sprint) : null,
                Tasks = ObjList(o, "tasks", GLabHubSprintTask.FromJson),
                UpdatedAt = Str(o, "updatedAt"),
            };
        }
    }
}
