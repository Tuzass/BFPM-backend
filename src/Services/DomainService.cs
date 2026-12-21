using Domain.Entities;
using Domain.Enums;
using Infrastructure.Database;
using Infrastructure.Entities;
using Infrastructure.Enums;
using Services.Exceptions;
using Microsoft.EntityFrameworkCore;
using Workflow.Enums;

namespace Services;

public static class DomainService
{
    public static async Task<bool> IsUserAssignedToProject(AppDbContext context, int userID, int projectID)
    {
        return await context.ProjectAssignments
            .AnyAsync(pa => pa.UserID == userID && pa.ProjectID == projectID);
    }

    public static async Task<bool> IsProjectOwnedByUser(AppDbContext context, int userID, int projectID)
    {
        return await context.Projects
            .AnyAsync(p => p.ID == projectID && p.OwnerID == userID);
    }

    public static async Task<bool> IsUserProjectManager(AppDbContext context, int userID, int projectID)
    {
        var project = await GetProjectByID(context, projectID);

        if (userID == project.OwnerID)
        {
            return true;
        }

        return await context.ProjectAssignments
            .AnyAsync(pa => pa.UserID == userID && pa.ProjectID == projectID && pa.Role == ProjectRole.Manager);
    }

    public static async Task<bool> IsProjectDuplicate(AppDbContext context, int ownerID, string projectName, int? projectID = null)
    {

        return await context.Projects
            .AnyAsync(p => p.ID != projectID && p.OwnerID == ownerID && p.Name == projectName);
    }

    public static async Task<bool> IsTaskDuplicate(AppDbContext context, int projectID, string taskName, int? taskID = null)
    {
        return await context.Tasks
            .AnyAsync(t => t.ID != taskID && t.ProjectID == projectID && t.Name == taskName);
    }

    public static async Task<bool> IsTagDuplicate(AppDbContext context, int projectID, string tagName, int? tagID = null)
    {
        return await context.Tags
            .AnyAsync(t => t.ID != tagID && t.ProjectID == projectID && t.Name == tagName);
    }

    public static bool RequiresOwnerPrivileges(ActionType actionType, DomainEntityType targetType)
    {
        if ((actionType == ActionType.DeleteEntity && targetType == DomainEntityType.Project)
         || (actionType == ActionType.ChangeAttribute && targetType == DomainEntityType.Project)
         || (actionType == ActionType.ChangeUserRole))
        {
            return true;
        }

        return false;
    }

    public static bool RequiresManagerPrivileges(ActionType actionType, DomainEntityType targetType)
    {
        if (actionType == ActionType.ChangeAttribute && targetType != DomainEntityType.Project)
        {
            return false;
        }

        return true;
    }

    public static async Task<Project> GetProjectByID(AppDbContext context, int projectID)
    {
        var project = await context.Projects
            .Where(p => p.ID == projectID)
            .SingleOrDefaultAsync();
        
        if (project is null)
        {
            throw new InexistentProjectException();
        }

        return project;
    }

    public static async Task<TaskItem> GetTaskByID(AppDbContext context, int taskID)
    {
        var task = await context.Tasks
            .Where(t => t.ID == taskID)
            .SingleOrDefaultAsync();
        
        if (task is null)
        {
            throw new InexistentTaskException();
        }

        return task;
    }

    public static async Task<Tag> GetTagByID(AppDbContext context, int tagID)
    { 
        var tag = await context.Tags
            .Where(t => t.ID == tagID)
            .SingleOrDefaultAsync();
        
        if (tag is null)
        {
            throw new InexistentTagException();
        }

        return tag;
    }

    public static async Task<List<User>> GetProjectMembers(AppDbContext context, int projectID)
    {
        return await context.ProjectAssignments
            .Where(pa => pa.ProjectID == projectID)
            .Join(
                context.Users,
                pa => pa.UserID,
                u => u.Id,
                (pa, u) => u)
            .ToListAsync();
    }

    public static async Task<ProjectRole> GetUserRoleInProject(AppDbContext context, int userID, int projectID)
    {
        var assignment = await context.ProjectAssignments
            .SingleOrDefaultAsync(pa => pa.UserID == userID && pa.ProjectID == projectID);
        
        if (assignment is null)
        {
            throw new UserNotAssignedToProjectException();
        }

        return assignment.Role;
    }

    public static async Task<List<User>> GetUsersAssignedToTask(AppDbContext context, int taskID)
    {
        return await context.TaskAssignments
            .Where(ta => ta.TaskID == taskID)
            .Join(
                context.Users,
                ta => ta.UserID,
                u => u.Id,
                (ta, u) => u)
            .ToListAsync();
    }

    public static async Task<List<Project>> GetProjectsByUser(AppDbContext context, int userID)
    {
        var assignedProjects = await context.ProjectAssignments
            .Where(pa => pa.UserID == userID)
            .Join(
                context.Projects,
                pa => pa.ProjectID,
                p => p.ID,
                (pa, p) => p)
            .ToListAsync();
        
        var ownedProjects = await context.Projects
            .Where(p => p.OwnerID == userID)
            .ToListAsync();
        
        ownedProjects.AddRange(assignedProjects);
        return ownedProjects;
    }

    public static async Task<List<TaskItem>> GetTasksByProject(AppDbContext context, int projectID)
    {
        return await context.Tasks
            .Where(t => t.ProjectID == projectID)
            .ToListAsync();
    }

    public static async Task<List<TaskItem>> GetTasksByTag(AppDbContext context, int tagID)
    {
        return await context.TaskTagLinks
            .Where(l => l.TagID == tagID)
            .Join(
                context.Tasks,
                l => l.TaskID,
                t => t.ID,
                (l, t) => t)
            .ToListAsync();
    }

    public static async Task<List<TaskItem>> GetTasksByStatus(AppDbContext context, int projectID, TaskItemStatus taskStatus)
    {
        return await context.Tasks
            .Where(t => t.ProjectID == projectID && t.Status == taskStatus)
            .ToListAsync();
    }

    public static async Task<List<TaskItem>> GetTasksByPriority(AppDbContext context, int projectID, TaskItemPriority taskPriority)
    {

        return await context.Tasks
            .Where(t => t.ProjectID == projectID && t.Priority == taskPriority)
            .ToListAsync();
    }

    public static async Task<List<TaskItem>> GetTasksByName(AppDbContext context, int projectID, string taskName)
    {

        return await context.Tasks
            .Where(t => t.ProjectID == projectID && t.Name.Contains(taskName))
            .ToListAsync();
    }

    public static async Task<List<TaskItem>> GetTasksAssignedToUser(AppDbContext context, int projectID, int userID)
    {
        return await context.TaskAssignments
            .Where(ta => ta.UserID == userID)
            .Join(
                context.Tasks,
                l => l.TaskID,
                t => t.ID,
                (l, t) => t)
            .Where(t => t.ProjectID == projectID)
            .ToListAsync();
    }

    public static async Task<List<Tag>> GetTagsByProject(AppDbContext context, int projectID)
    {
        return await context.Tags
            .Where(t => t.ProjectID == projectID)
            .ToListAsync();
    }

    public static async Task<List<Tag>> GetTagsByTask(AppDbContext context, int taskID)
    {
        return await context.TaskTagLinks
            .Where(l => l.TaskID == taskID)
            .Join(
                context.Tags,
                l => l.TagID,
                t => t.ID,
                (l, t) => t)
            .ToListAsync();
    }

    public static async Task<List<Tag>> GetTagsByName(AppDbContext context, int projectID, string tagName)
    {
        return await context.Tags
            .Where(t => t.ProjectID == projectID && t.Name.Contains(tagName))
            .ToListAsync();
    }

    public static async Task<List<TaskTagLink>> GetTaskTagLinksByProject(AppDbContext context, int projectID)
    {
        return await context.Tasks
            .Where(t => t.ProjectID == projectID)
            .Join(
                context.TaskTagLinks,
                t => t.ID,
                ttl => ttl.TaskID,
                (t, ttl) => ttl
            ).ToListAsync();
    }

    public static async Task<int> CreateProject(AppDbContext context, Project project, List<TaskItem> tasks, List<Tag> tags, List<TaskTagLink> taskTagLinks)
    {
        var isDuplicate = await context.Projects
            .AnyAsync(p => p.OwnerID == project.OwnerID && p.Name == project.Name);
        
        if (isDuplicate)
        {
            throw new DuplicateProjectException();
        }

        context.Projects.Add(project);
        await context.SaveChangesAsync();

        List<TaskItem> newTasks = [];
        foreach (var task in tasks)
        {
            TaskItem newTask = new(project.ID, task.Name, task.Description, task.Status, task.Priority, task.DueDate, null, null);

            if (task.Status == TaskItemStatus.Completed)
            {
                newTask.ChangeStatus(TaskItemStatus.Todo);
                newTask.Complete();
            }

            newTasks.Add(newTask);
        }

        List<Tag> newTags = [];
        foreach (var tag in tags)
        {
            Tag newTag = new(project.ID, tag.Name);
            newTags.Add(newTag);
        }

        context.Tasks.AddRange(newTasks);
        context.Tags.AddRange(newTags);
        await context.SaveChangesAsync();

        List<TaskTagLink> newLinks = [];
        foreach (var link in taskTagLinks)
        {
            int newTaskID = newTasks[link.TaskID].ID;
            int newTagID = newTags[link.TagID].ID;

            newLinks.Add(new(newTaskID, newTagID));
        }

        context.TaskTagLinks.AddRange(newLinks);
        await WorkflowEngine.CreateSystemActionPreferences(context, project.ID);
        await context.SaveChangesAsync();

        return project.ID;
    }

    public static async Task<TaskItem> CreateTaskFromChange(AppDbContext context, int projectID, Change change)
    {
        var isDuplicate = await context.Tasks
            .AnyAsync(t => t.ProjectID == projectID && t.Name == change.Name);
        
        if (isDuplicate)
        {
            throw new DuplicateTaskException();
        }

        var status = change.Status switch
        {
            DomainEntityStatus.Todo => TaskItemStatus.Todo,
            DomainEntityStatus.InProgress => TaskItemStatus.InProgress,
            DomainEntityStatus.OnHold => TaskItemStatus.OnHold,
            DomainEntityStatus.Blocked => TaskItemStatus.Blocked,
            DomainEntityStatus.Completed => TaskItemStatus.Completed,
            _ => TaskItemStatus.Todo
        };

        return new(projectID, change.Name!, change.Description!, status, change.Priority!.Value, change.DueDate, null, null);
    }

    public static async Task CreateTask(AppDbContext context, TaskItem task)
    {
        var isDuplicate = await context.Tasks
            .AnyAsync(t => t.ProjectID == task.ProjectID && t.Name == task.Name);
        
        if (isDuplicate)
        {
            throw new DuplicateTaskException();
        }

        context.Tasks.Add(task);
    }

    public static async Task CreateTag(AppDbContext context, Tag tag)
    {
        var isDuplicate = await context.Tags
            .AnyAsync(t => t.ProjectID == tag.ProjectID && t.Name == tag.Name);
        
        if (isDuplicate)
        {
            throw new DuplicateTagException();
        }

        context.Tags.Add(tag);
    }

    public static async Task AssignTagToTask(AppDbContext context, int taskID, int tagID)
    {
        var isDuplicate = await context.TaskTagLinks
            .AnyAsync(l => l.TaskID == taskID && l.TagID == tagID);

        if (!isDuplicate)
        {
            TaskTagLink newLink = new(taskID, tagID);
            context.TaskTagLinks.Add(newLink);
        }
    }

    public static async Task RemoveTagFromTask(AppDbContext context, int taskID, int tagID)
    {
        var linkExists = await context.TaskTagLinks
            .AnyAsync(l => l.TaskID == taskID && l.TagID == tagID);
        
        if (linkExists)
        {
            TaskTagLink link = new(taskID, tagID);
            context.TaskTagLinks.Remove(link);
        }
    }

    public static async Task ChangeUserRole(AppDbContext context, int projectID, int userID, ProjectRole newRole)
    {
        var projectAssignment = await context.ProjectAssignments
            .SingleOrDefaultAsync(pa => pa.UserID == userID && pa.ProjectID == projectID);

        if (projectAssignment is null)
        {
            throw new UserNotAssignedToProjectException();
        }

        projectAssignment.Role = newRole;
    }

    public static async Task ApplyChange(AppDbContext context, Change change)
    {
        switch (change.TargetType)
        {
            case DomainEntityType.Project:
                var project = await context.Projects
                    .SingleOrDefaultAsync(f => f.ID == change.TargetID);
                
                if (project is null)
                {
                    throw new InexistentProjectException();
                }

                if (change.Name is not null)
                {
                    project.Name = change.Name;
                }

                if (change.Description is not null)
                {
                    project.Description = change.Description;
                }

                if (change.Status is not null)
                {
                    switch (change.Status)
                    {
                        case DomainEntityStatus.Active:
                            project.ChangeStatus(ProjectStatus.Active);
                            break;
                        
                        case DomainEntityStatus.Archived:
                            project.ChangeStatus(ProjectStatus.Archived);
                            break;
                        
                        case DomainEntityStatus.OnHold:
                            project.ChangeStatus(ProjectStatus.OnHold);
                            break;
                        
                        case DomainEntityStatus.Completed:
                            project.Complete();
                            break;
                        
                        default:
                            throw new UnexpectedProjectStatusException();
                    }
                }

                if (change.Name is not null
                 || change.Description is not null
                 || change.Status is not null)
                {
                    project.IncreaseVersion();                        
                }

                break;
            
            case DomainEntityType.Task:
                var task = await context.Tasks
                    .SingleOrDefaultAsync(f => f.ID == change.TargetID);
                
                if (task is null)
                {
                    throw new InexistentTaskException();
                }

                if (change.Name is not null)
                {
                    task.Name = change.Name;
                }

                if (change.Description is not null)
                {
                    task.Description = change.Description;
                }

                if (change.Status is not null)
                {
                    switch (change.Status)
                    {
                        case DomainEntityStatus.InProgress:
                            task.ChangeStatus(TaskItemStatus.InProgress);
                            break;
                        
                        case DomainEntityStatus.Todo:
                            task.ChangeStatus(TaskItemStatus.Todo);
                            break;
                        
                        case DomainEntityStatus.OnHold:
                            task.ChangeStatus(TaskItemStatus.OnHold);
                            break;
                        
                        case DomainEntityStatus.Blocked:
                            task.ChangeStatus(TaskItemStatus.Blocked);
                            break;
                        
                        case DomainEntityStatus.Completed:
                            task.Complete();
                            break;
                        
                        default:
                            throw new UnexpectedTaskStatusException();
                    }
                }

                if (change.Priority is not null)
                {
                    task.Priority = change.Priority switch
                    {
                        TaskItemPriority.Low => TaskItemPriority.Low,
                        TaskItemPriority.Medium => TaskItemPriority.Medium,
                        TaskItemPriority.High => TaskItemPriority.High,
                        TaskItemPriority.Urgent => TaskItemPriority.Urgent,
                        _ => throw new UnexpectedTaskPriorityException(),
                    };
                }

                if (change.DueDateChanged)
                {
                    task.ChangeDueDate(change.DueDate);
                }

                if (change.Name is not null
                    || change.Description is not null
                    || change.Status is not null
                    || change.Priority is not null
                    || change.DueDateChanged)
                {
                    task.IncreaseVersion();                        
                }

                break;
            
            case DomainEntityType.Tag:
                var tag = await context.Tags
                    .SingleOrDefaultAsync(f => f.ID == change.TargetID);
                
                if (tag is null)
                {
                    throw new InexistentTagException();
                }

                if (change.Name is not null)
                {
                    tag.Name = change.Name;
                    tag.IncreaseVersion();                        
                }

                break;
        }
    }

    public static async Task DeleteProject(AppDbContext context, int projectID)
    {
        var projectExists = await context.Projects
            .AnyAsync(f => f.ID == projectID);
        
        if (!projectExists)
        {
            return;
        }

        Project? project = await context.Projects
            .Where(f => f.ID == projectID)
            .SingleAsync();
        
        context.Projects.Remove(project);
    }

    public static async Task DeleteTask(AppDbContext context, int taskID)
    {
        var taskExists = await context.Tasks
            .AnyAsync(f => f.ID == taskID);
        
        if (!taskExists)
        {
            return;
        }

        TaskItem? task = await context.Tasks
            .Where(f => f.ID == taskID)
            .SingleAsync();
        
        context.Tasks.Remove(task);
    }

    public static async Task DeleteTag(AppDbContext context, int tagID)
    {
        var tagExists = await context.Tags
            .AnyAsync(f => f.ID == tagID);
        
        if (!tagExists)
        {
            return;
        }

        Tag? tag = await context.Tags
            .Where(f => f.ID == tagID)
            .SingleAsync();
        
        context.Tags.Remove(tag);
    }

    public static async Task AssignUserToProject(AppDbContext context, int userID, int projectID, ProjectRole role)
    {
        var alreadyAssigned = await context.ProjectAssignments
            .AnyAsync(pa => pa.UserID == userID && pa.ProjectID == projectID);
        
        if (alreadyAssigned)
        {
            return;
        }

        context.ProjectAssignments.Add(new(userID, projectID, role));
    }

    public static async Task AssignUserToTask(AppDbContext context, int userID, int taskID)
    {
        var task = await context.Tasks.SingleAsync(t => t.ID == taskID);

        var assignedToProject = await context.ProjectAssignments
            .AnyAsync(pa => pa.UserID == userID && pa.ProjectID == task.ProjectID);
        
        if (!assignedToProject)
        {
            throw new UserNotAssignedToProjectException();
        }
        
        var alreadyAssigned = await context.TaskAssignments
            .AnyAsync(pa => pa.UserID == userID && pa.TaskID == taskID);
        
        if (alreadyAssigned)
        {
            return;
        }

        context.TaskAssignments.Add(new(userID, taskID));
    }

    public static async Task UnassignUserFromProject(AppDbContext context, int userID, int projectID)
    {
        var assignment = await context.ProjectAssignments
            .SingleOrDefaultAsync(pa => pa.UserID == userID && pa.ProjectID == projectID);
        
        if (assignment is null)
        {
            return;
        }

        context.ProjectAssignments.Remove(assignment);
    }

    public static async Task UnassignUserFromTask(AppDbContext context, int userID, int taskID)
    {
        var assignment = await context.TaskAssignments
            .SingleOrDefaultAsync(pa => pa.UserID == userID && pa.TaskID == taskID);
        
        if (assignment is null)
        {
            return;
        }

        context.TaskAssignments.Remove(assignment);
    }
}
