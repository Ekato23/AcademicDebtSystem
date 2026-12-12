using Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;

namespace AcademicDebtAPI.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/groups")]
    [Tags("Учебные группы")]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public class GroupsController : ControllerBase
    {
        AdmissionAPI admissionAPI;

        public GroupsController(IOptions<AdmissionAPI> admissionAPI)
        {
            this.admissionAPI = admissionAPI.Value;
        }

        /// <summary>
        /// Получение списка всех учебных групп
        /// </summary>
        /// <returns>Список учебных групп</returns>
        /// <response code="200">Список получен</response>
        /// <response code="500">Внутренняя ошибка сервера</response>
        /// <response code="502">Некорректный ответ внешнего сервера</response>
        /// <response code="503">Сервис групп недоступен</response>
        [HttpGet]
        [ProducesResponseType(typeof(List<Group>), 200)]
        [ProducesResponseType(500)]
        [ProducesResponseType(502)]
        [ProducesResponseType(503)]
        public async Task<ActionResult> GetGroups()
        {
            try
            {
                List<Group> groups = new List<Group>();

                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);

                    using (HttpRequestMessage request =
                        new HttpRequestMessage(
                            HttpMethod.Get,
                            admissionAPI.Url.TrimEnd('/') +
                            "/api/Groups"))
                    {
                        using var response = await client.SendAsync(request);

                        if (response.StatusCode == HttpStatusCode.OK)
                        {
                            groups = await response.Content
                                .ReadFromJsonAsync<List<Group>>();

                            if (groups == null)
                                return StatusCode(502,
                                    "Некорректный ответ сервера групп");
                        }
                        else
                            return StatusCode(503,
                                "Сервис учебных групп недоступен");
                    }
                }

                return StatusCode(200,
                    groups.OrderBy(g => g.Name).ToList());
            }
            catch (HttpRequestException)
            {
                return StatusCode(503,
                    "Не удалось подключиться к серверу групп");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503,
                    "Сервер групп не отвечает");
            }
            catch (System.Text.Json.JsonException)
            {
                return StatusCode(502,
                    "Ошибка формата данных учебных групп");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);

                return StatusCode(500,
                    "Ошибка получения учебных групп");
            }
        }

        /// <summary>
        /// Получение учебной группы по ID
        /// </summary>
        /// <param name="id">ID учебной группы</param>
        /// <returns>Учебная группа</returns>
        /// <response code="200">Группа найдена</response>
        /// <response code="400">Некорректный ID</response>
        /// <response code="404">Группа не найдена</response>
        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(Group), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        [ProducesResponseType(500)]
        [ProducesResponseType(502)]
        [ProducesResponseType(503)]
        public async Task<ActionResult> GetGroup(long id)
        {
            try
            {
                if (id <= 0)
                    return StatusCode(400,
                        "Некорректный ID группы");

                Group? group = null;

                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);

                    using (HttpRequestMessage request =
                        new HttpRequestMessage(
                            HttpMethod.Get,
                            admissionAPI.Url.TrimEnd('/') +
                            "/api/Groups/" + id))
                    {
                        using var response = await client.SendAsync(request);

                        if (response.StatusCode == HttpStatusCode.OK)
                        {
                            group = await response.Content
                                .ReadFromJsonAsync<Group>();
                        }
                        else if (response.StatusCode ==
                                 HttpStatusCode.NotFound)
                        {
                            return StatusCode(404,
                                "Учебная группа не найдена");
                        }
                        else
                            return StatusCode(503,
                                "Сервис учебных групп недоступен");
                    }
                }

                if (group == null || group.Id != id)
                    return StatusCode(502,
                        "Некорректный ответ сервера групп");

                return StatusCode(200, group);
            }
            catch (HttpRequestException)
            {
                return StatusCode(503,
                    "Не удалось подключиться к серверу групп");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503,
                    "Сервер групп не отвечает");
            }
            catch (System.Text.Json.JsonException)
            {
                return StatusCode(502,
                    "Ошибка формата данных группы");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);

                return StatusCode(500,
                    "Ошибка получения учебной группы");
            }
        }
    }
}